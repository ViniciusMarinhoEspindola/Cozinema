import type { Metadata, Viewport } from "next";
import { fontVariables } from "./fonts";
import "./globals.css";

export const metadata: Metadata = {
  title: { default: "Cozinema", template: "%s | Cozinema" },
  description: "Receitas de comidas que aparecem em filmes, séries e animes.",
};

export const viewport: Viewport = {
  colorScheme: "light dark",
  themeColor: "#ffc94d",
};

export default function RootLayout({ children }: LayoutProps<"/">) {
  return (
    <html lang="pt-BR" className={fontVariables}>
      <body>{children}</body>
    </html>
  );
}
