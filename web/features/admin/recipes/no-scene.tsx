import Link from "next/link";
import { Notice } from "@/components/ui/notice";

export function NoScene({ dishId }: { dishId: string }) {
  return (
    <Notice>
      O prato ainda não tem cena. Mesmo com a receita publicada, ele continua
      fora do site.{" "}
      <Link
        href={`/admin/pratos/${dishId}`}
        className="font-bold underline underline-offset-4"
      >
        Adicionar uma cena
      </Link>
    </Notice>
  );
}
