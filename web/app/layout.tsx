import type { Metadata } from "next";
import "./globals.css";

export const metadata: Metadata = {
  title: "Cozinema",
  description: "Receitas de comidas que aparecem em filmes, séries e animes.",
};

export default function RootLayout({ children }: LayoutProps<"/">) {
  return (
    <html lang="pt-BR">
      <body>{children}</body>
    </html>
  );
}
