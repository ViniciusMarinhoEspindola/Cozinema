using Cozinema.Domain.Catalog;

namespace Cozinema.Application.CatalogAdmin.Ingredients;

/// <summary>Every field of an ingredient. Saving replaces all of them.</summary>
/// <param name="AllergensReviewed">False when the list may lack something.</param>
public sealed record IngredientInput(string Name, IReadOnlyList<Allergen> Allergens, bool AllergensReviewed);

/// <param name="Version">Goes back when saving or deleting.</param>
public sealed record AdminIngredient(
    Guid Id, uint Version, string Name, IReadOnlyList<Allergen> Allergens, bool AllergensReviewed);
