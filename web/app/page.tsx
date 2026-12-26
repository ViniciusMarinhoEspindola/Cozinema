import { BrandMark } from "@/components/brand/brand-mark";

export default function HomePage() {
  return (
    <>
      <header className="on-color bg-brand">
        <div className="mx-auto flex max-w-3xl items-center gap-3 px-4 py-6">
          <BrandMark className="w-16 shrink-0 sm:w-20" />
          <div>
            <h1 className="text-4xl sm:text-5xl">Cozinema</h1>
            <p className="mt-1 text-lg font-semibold">O prato em cena</p>
          </div>
        </div>
      </header>
      <main className="mx-auto max-w-3xl px-4 py-8">
        <p>Site em construção.</p>
      </main>
    </>
  );
}
