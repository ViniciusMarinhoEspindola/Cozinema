import { Figtree, Lilita_One } from "next/font/google";

// Downloaded during the build and served by the site itself.
const figtree = Figtree({ subsets: ["latin"], variable: "--font-figtree" });
const lilitaOne = Lilita_One({
  subsets: ["latin"],
  weight: "400",
  variable: "--font-lilita-one",
});

export const fontVariables = `${figtree.variable} ${lilitaOne.variable}`;
