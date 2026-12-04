import type { Metadata } from "next";
import "./globals.css";

export const metadata: Metadata = {
  title: "Svaram",
  description: "Private, local-first voice typing for Windows.",
};

export default function RootLayout({ children }: LayoutProps<"/">) {
  return (
    <html lang="en">
      <body>{children}</body>
    </html>
  );
}
