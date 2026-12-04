using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace Svaram.Transcription;

public sealed class SvaramTranscriptionClient : ISvaramTranscriptionClient, IDisposable
{
    private static readonly Uri DeepgramListenEndpoint = new(
        "https://api.deepgram.com/v1/listen?model=nova-3&language=multi&smart_format=true&punctuate=true");

    private readonly HttpClient _api;
    private readonly HttpClient _deepgram;
    private readonly ISvaramAuthClient _auth;

    public SvaramTranscriptionClient(
        SvaramApiConfiguration configuration,
        ISvaramAuthClient auth)
    {
        _auth = auth;
        _api = new HttpClient { BaseAddress = configuration.BaseUri, Timeout = TimeSpan.FromSeconds(30) };
        _deepgram = new HttpClient { Timeout = TimeSpan.FromMinutes(3) };
    }

    public async Task<TranscriptionResult> TranscribeAsync(
        string audioFilePath,
        TimeSpan recordingDuration,
        CancellationToken cancellationToken = default)
    {
        if (!File.Exists(audioFilePath))
        {
            throw new FileNotFoundException("The recording file could not be found.", audioFilePath);
        }
        if (recordingDuration <= TimeSpan.Zero)
        {
            throw new InvalidDataException("The recording is empty.");
        }

        var idempotencyKey = Guid.NewGuid().ToString();
        var reservation = await AuthorizeAsync(idempotencyKey, recordingDuration, cancellationToken);
        try
        {
            var response = await UploadAsync(audioFilePath, reservation.AccessToken, cancellationToken);
            if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                response.Dispose();
                reservation = await AuthorizeAsync(idempotencyKey, recordingDuration, cancellationToken);
                response = await UploadAsync(audioFilePath, reservation.AccessToken, cancellationToken);
            }

            using (response)
            {
                if (!response.IsSuccessStatusCode)
                {
                    if ((int)response.StatusCode < 500)
                    {
                        await ReportFailureAsync(reservation.SessionId, $"DEEPGRAM_{(int)response.StatusCode}", cancellationToken);
                    }
                    throw new HttpRequestException(
                        $"Transcription provider returned HTTP {(int)response.StatusCode}.",
                        null,
                        response.StatusCode);
                }

                var result = await ParseResponseAsync(response, reservation.SessionId, cancellationToken);
                await CompleteAsync(result, cancellationToken);
                return result;
            }
        }
        catch (Exception exception) when (
            exception is not OperationCanceledException &&
            exception is not HttpRequestException { StatusCode: not null } &&
            exception is not InvalidDataException)
        {
            await ReportFailureAsync(reservation.SessionId, "TRANSCRIPTION_FAILED", cancellationToken);
            throw;
        }
    }

    public void Dispose()
    {
        _api.Dispose();
        _deepgram.Dispose();
    }

    private async Task<AuthorizationResult> AuthorizeAsync(
        string idempotencyKey,
        TimeSpan duration,
        CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "api/transcription/authorize")
        {
            Content = JsonContent.Create(new { requestedSeconds = Math.Max(1, (int)Math.Ceiling(duration.TotalSeconds)) }),
        };
        request.Headers.Add("Idempotency-Key", idempotencyKey);
        await AddAccessTokenAsync(request, cancellationToken);
        using var response = await _api.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw await CreateApiExceptionAsync(response, cancellationToken);
        }
        using var json = await JsonDocument.ParseAsync(
            await response.Content.ReadAsStreamAsync(cancellationToken),
            cancellationToken: cancellationToken);
        var root = json.RootElement;
        return new AuthorizationResult(
            root.GetProperty("sessionId").GetString()!,
            root.GetProperty("accessToken").GetString()!);
    }

    private async Task<HttpResponseMessage> UploadAsync(
        string audioFilePath,
        string accessToken,
        CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, DeepgramListenEndpoint);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        var stream = new FileStream(
            audioFilePath,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            64 * 1024,
            FileOptions.Asynchronous | FileOptions.SequentialScan);
        var content = new StreamContent(stream);
        content.Headers.ContentType = new MediaTypeHeaderValue("audio/wav");
        request.Content = content;
        try
        {
            return await _deepgram.SendAsync(
                request,
                HttpCompletionOption.ResponseHeadersRead,
                cancellationToken);
        }
        catch
        {
            content.Dispose();
            throw;
        }
    }

    private async Task<TranscriptionResult> ParseResponseAsync(
        HttpResponseMessage response,
        string sessionId,
        CancellationToken cancellationToken)
    {
        using var json = await JsonDocument.ParseAsync(
            await response.Content.ReadAsStreamAsync(cancellationToken),
            cancellationToken: cancellationToken);
        var root = json.RootElement;
        var requestId = root.GetProperty("metadata").GetProperty("request_id").GetString();
        var duration = root.GetProperty("metadata").GetProperty("duration").GetDouble();
        var channels = root.GetProperty("results").GetProperty("channels");
        if (string.IsNullOrWhiteSpace(requestId) || channels.GetArrayLength() == 0)
        {
            throw new InvalidDataException("The transcription response did not contain a result.");
        }
        var channel = channels[0];
        var alternatives = channel.GetProperty("alternatives");
        if (alternatives.GetArrayLength() == 0)
        {
            throw new InvalidDataException("The provider did not return a transcript.");
        }
        var transcript = alternatives[0].GetProperty("transcript").GetString() ?? string.Empty;
        var language = channel.TryGetProperty("detected_language", out var detectedLanguage)
            ? detectedLanguage.GetString()
            : null;
        if (string.IsNullOrWhiteSpace(transcript) || !double.IsFinite(duration) || duration <= 0)
        {
            throw new InvalidDataException("The provider returned an empty transcript or invalid duration.");
        }
        return new TranscriptionResult(sessionId, requestId, transcript, duration, language);
    }

    private async Task CompleteAsync(
        TranscriptionResult result,
        CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "api/transcription/complete")
        {
            Content = JsonContent.Create(new
            {
                result.SessionId,
                result.ProviderRequestId,
                actualDurationSeconds = (int)Math.Ceiling(result.DurationSeconds),
                result.Transcript,
            }),
        };
        await AddAccessTokenAsync(request, cancellationToken);
        using var response = await _api.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw await CreateApiExceptionAsync(response, cancellationToken);
        }
    }

    private async Task ReportFailureAsync(
        string sessionId,
        string failureCode,
        CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "api/transcription/failure")
        {
            Content = JsonContent.Create(new { sessionId, failureCode }),
        };
        await AddAccessTokenAsync(request, cancellationToken);
        using var response = await _api.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw await CreateApiExceptionAsync(response, cancellationToken);
        }
    }

    private async Task AddAccessTokenAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var token = await _auth.GetAccessTokenAsync(cancellationToken);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }

    private static async Task<Exception> CreateApiExceptionAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        var detail = $"Svaram API returned HTTP {(int)response.StatusCode}.";
        try
        {
            using var json = await JsonDocument.ParseAsync(
                await response.Content.ReadAsStreamAsync(cancellationToken),
                cancellationToken: cancellationToken);
            if (json.RootElement.TryGetProperty("error", out var error) &&
                error.ValueKind == JsonValueKind.String)
            {
                detail = error.GetString()!;
            }
        }
        catch (JsonException)
        {
        }
        return new HttpRequestException(detail, null, response.StatusCode);
    }

    private sealed record AuthorizationResult(string SessionId, string AccessToken);
}
