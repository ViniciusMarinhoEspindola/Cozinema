"use client";

import { useRouter } from "next/navigation";
import { useState } from "react";
import { difficultyLabels, unitNames } from "@/features/recipe";
import type { components } from "@/lib/api/schema";
import { formatClock } from "../clock";
import { EditForm } from "../edit-form";
import { ChoiceField, LongTextField, SelectField, TextField } from "../fields";
import { textOf } from "../form-data";
import { ItemPicker } from "../item-picker";
import { LineList } from "./line-list";
import { formatQuantityInput, lineField, readRecipe } from "./recipe-data";

type Schemas = components["schemas"];

const MAX_INGREDIENTS = 100;
const MAX_STEPS = 30;

const difficulties = (["Easy", "Medium", "Hard"] as const).map((value) => ({
  value,
  label: difficultyLabels[value],
}));

/** Two units have the same name in a recipe, and the person has to know which one they choose. */
const unitDetails: Partial<Record<Schemas["Unit"], string>> = {
  Leaf: "folha (de planta)",
  Sheet: "folha (de massa ou de alga)",
};

const units = (
  Object.entries(unitNames) as [Schemas["Unit"], readonly [string, string]][]
).map(([value, [one]]) => ({ value, label: unitDetails[value] ?? one }));

/** Changes the draft of a recipe. Without a recipe, it creates one, which starts as a draft. */
export function RecipeForm({
  recipe,
}: {
  recipe?: { id: string; draft: Schemas["AdminRecipeDraft"] };
}) {
  const router = useRouter();
  const content = recipe?.draft.content;
  return (
    <EditForm<Schemas["AdminRecipe"]>
      path={recipe ? `/admin/recipes/${recipe.id}/draft` : "/admin/recipes"}
      version={recipe?.draft.version}
      savedVersion={(saved) => saved.draft?.version}
      submitLabel={recipe ? "Salvar rascunho" : "Criar rascunho"}
      savedText="Rascunho salvo. O site ainda não mudou."
      onSaved={
        recipe ? undefined : ({ id }) => router.push(`/admin/receitas/${id}`)
      }
      read={(data) => {
        const result = readRecipe(data);
        if (recipe) return result;
        const dishId = textOf(data, "dishId");
        const invalid = [
          ...(dishId ? [] : ["dishId"]),
          ...("invalid" in result ? result.invalid : []),
        ];
        if (invalid.length > 0 || "invalid" in result) return { invalid };
        return {
          body: { ...result.body, dishId } satisfies Schemas["NewRecipeInput"],
        };
      }}
    >
      {!recipe && <DishPicker />}
      <TextField
        name="name"
        label="Nome"
        defaultValue={content?.name ?? ""}
        required
        maxLength={100}
        hint="O que diferencia esta receita das outras do prato, como “Do zero”."
        rule="Preencha o nome, com até 100 letras."
      />
      <LongTextField
        name="description"
        label="Descrição (opcional)"
        defaultValue={content?.description ?? ""}
        maxLength={300}
        rule="Use até 300 letras."
      />
      <div className="grid gap-5 sm:grid-cols-2">
        <TextField
          name="servings"
          label="Porções"
          type="number"
          inputMode="numeric"
          required
          min={1}
          max={9999}
          defaultValue={content?.servings ?? ""}
          rule="Use um número a partir de 1."
        />
        <TextField
          name="minutes"
          label="Minutos de preparo"
          type="number"
          inputMode="numeric"
          required
          min={1}
          max={9999}
          defaultValue={content?.minutes ?? ""}
          rule="Use um número a partir de 1."
        />
      </div>
      <ChoiceField
        name="difficulty"
        label="Dificuldade"
        options={difficulties}
        defaultValue={content?.difficulty}
        rule="Escolha a dificuldade."
      />
      <ChoiceField
        name="containsAlcohol"
        label="Leva álcool?"
        options={[
          { value: "yes", label: "Sim" },
          { value: "no", label: "Não" },
        ]}
        defaultValue={content && (content.containsAlcohol ? "yes" : "no")}
        hint="Conta também o que é cozido, como vinho no molho."
        rule="Responda se a receita leva álcool."
      />
      <LineList
        name="ingredients"
        title="Ingredientes"
        hint="Sem quantidade, aparece “a gosto”. Sem unidade, é contado, como em “2 ovos”."
        itemLabel="Ingrediente"
        max={MAX_INGREDIENTS}
        values={content?.ingredients ?? []}
      >
        {(line, index) => <IngredientLine line={line} index={index} />}
      </LineList>
      <LineList
        name="steps"
        title="Preparo"
        hint="Cada passo aparece sozinho na tela do modo cozinhar."
        itemLabel="Passo"
        max={MAX_STEPS}
        values={content?.steps ?? []}
      >
        {(step, index) => (
          <>
            <LongTextField
              name={lineField("steps", index, "text")}
              label="O que fazer"
              defaultValue={step?.text ?? ""}
              required
              maxLength={1000}
              autoFocus={!step}
              rule="Escreva o passo, com até 1000 letras, ou remova."
            />
            <TextField
              name={lineField("steps", index, "timerSeconds")}
              label="Timer (opcional)"
              defaultValue={
                step?.timerSeconds == null ? "" : formatClock(step.timerSeconds)
              }
              autoComplete="off"
              hint="Minutos e segundos, como 8:00."
              rule="Use minutos e segundos, como 8:00 ou 0:30, ou deixe vazio."
            />
          </>
        )}
      </LineList>
    </EditForm>
  );
}

/** The name can be the same in two dishes, and the slug cannot. */
function describeDish({ slug, isVisible }: Schemas["AdminDishItem"]) {
  return `${slug}, ${isVisible ? "no site" : "fora do site"}`;
}

function DishPicker() {
  const [dish, setDish] = useState<Schemas["AdminDishItem"] | null>(null);
  return (
    <ItemPicker<Schemas["AdminDishItem"]>
      name="dishId"
      label="Prato"
      hint="Não muda depois de criar a receita. Digite parte do nome."
      rule="Busque e escolha o prato."
      refusedChoice="Este prato não pode ser usado. Ele pode ter sido apagado. Escolha outro."
      path="/admin/dishes"
      describe={describeDish}
      selected={dish}
      selectedDetail={dish ? describeDish(dish) : ""}
      onSelect={setDish}
    />
  );
}

function IngredientLine({
  line,
  index,
}: {
  line: Schemas["AdminRecipeIngredient"] | undefined;
  index: number;
}) {
  const [ingredient, setIngredient] = useState<{
    id: string;
    name: string;
  } | null>(line ? { id: line.ingredientId, name: line.name } : null);
  const name = (field: string) => lineField("ingredients", index, field);
  return (
    <>
      <ItemPicker<Schemas["AdminIngredient"]>
        name={name("ingredientId")}
        label="Nome"
        rule="Busque e escolha o ingrediente, ou remova."
        refusedChoice="Este ingrediente não pode ser usado. Ele pode ter sido apagado. Escolha outro."
        path="/admin/ingredients"
        describe={({ allergensReviewed }) =>
          allergensReviewed ? "" : "Alérgenos incompletos"
        }
        selected={ingredient}
        onSelect={setIngredient}
        startsFocused={!line}
      />
      <div className="grid gap-4 sm:grid-cols-2">
        <TextField
          name={name("quantity")}
          label="Quantidade (opcional)"
          defaultValue={formatQuantityInput(line?.quantity ?? null)}
          inputMode="decimal"
          autoComplete="off"
          rule="Use um número maior que zero, como 1500 ou 1,5, sem ponto de milhar e com até 3 casas, ou deixe vazio."
        />
        <SelectField
          name={name("unit")}
          label="Unidade (opcional)"
          defaultValue={line?.unit ?? ""}
          rule="Preencha a quantidade para usar uma unidade."
        >
          <option value="">Sem unidade</option>
          {units.map(({ value, label }) => (
            <option key={value} value={value}>
              {label}
            </option>
          ))}
        </SelectField>
        <TextField
          name={name("note")}
          label="Detalhe (opcional)"
          defaultValue={line?.note ?? ""}
          maxLength={200}
          hint="Como “picada”."
          rule="Use até 200 letras."
        />
        <TextField
          name={name("substitute")}
          label="Substituto (opcional)"
          defaultValue={line?.substitute ?? ""}
          maxLength={200}
          hint="Completa “Não achou? Use …”."
          rule="Use até 200 letras."
        />
      </div>
    </>
  );
}
