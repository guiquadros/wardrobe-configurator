import type { Metadata } from "next";
import "./globals.css";

export const metadata: Metadata = {
  title: "Formify — Wardrobe Studio",
  description: "Design a made-to-measure wardrobe in 3D.",
};

export default function RootLayout({ children }: Readonly<{ children: React.ReactNode }>) {
  return (
    <html lang="en">
      <body>{children}</body>
    </html>
  );
}
