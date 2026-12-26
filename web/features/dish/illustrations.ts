import type { StaticImageData } from "next/image";
import generic from "./illustrations/generic.svg";
import lamen from "./illustrations/lamen-com-presunto.svg";
import omelete from "./illustrations/omelete-com-batata-chips.svg";
import onigiri from "./illustrations/onigiri.svg";
import porco from "./illustrations/porco-assado-de-batata.svg";
import ratatouille from "./illustrations/ratatouille-em-rodelas.svg";
import sanduiche from "./illustrations/sanduiche-com-pao-no-molho.svg";
import whiteRussian from "./illustrations/white-russian.svg";

export type Illustration = {
  image: StaticImageData;
  /** Class of the color behind the drawing. */
  background: string;
};

const genericIllustration: Illustration = {
  image: generic,
  background: "bg-dish-yellow",
};

/** By the "illustration" key of the API. */
const illustrations = new Map<string, Illustration>([
  ["lamen-com-presunto", { image: lamen, background: "bg-dish-sky" }],
  ["omelete-com-batata-chips", { image: omelete, background: "bg-dish-blue" }],
  ["porco-assado-de-batata", { image: porco, background: "bg-dish-yellow" }],
  [
    "sanduiche-com-pao-no-molho",
    { image: sanduiche, background: "bg-dish-purple" },
  ],
  ["onigiri", { image: onigiri, background: "bg-dish-pink" }],
  [
    "ratatouille-em-rodelas",
    { image: ratatouille, background: "bg-dish-green" },
  ],
  ["white-russian", { image: whiteRussian, background: "bg-dish-orange" }],
]);

/** A key without a drawing gets the generic one. */
export function getIllustration(key: string): Illustration {
  return illustrations.get(key) ?? genericIllustration;
}
