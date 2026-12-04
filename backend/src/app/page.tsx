import styles from "./page.module.css";

export default function Home() {
  return (
    <main className={styles.page}>
      <section className={styles.panel}>
        <div className={styles.brand}>
          <span className={styles.mark} aria-hidden="true">S</span>
          <span>Svaram</span>
        </div>
        <p className={styles.eyebrow}>VOICE, AT YOUR PACE</p>
        <h1>Speak naturally.<br />Keep your flow.</h1>
        <p className={styles.description}>
          Svaram is being built as a private, local-first voice typing tool for Windows.
          Recordings stay on this device until you choose to stop.
        </p>
        <div className={styles.status} role="status">
          <span className={styles.dot} />
          Development foundation
        </div>
        <p className={styles.note}>
          Cloud transcription and account features are not enabled in this scaffold.
        </p>
      </section>
    </main>
  );
}
