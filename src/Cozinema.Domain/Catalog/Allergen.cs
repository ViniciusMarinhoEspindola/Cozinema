namespace Cozinema.Domain.Catalog;

/// <summary>Annex III of Anvisa's RDC 727/2022, except latex, which is not an ingredient.</summary>
public enum Allergen
{
    /// <summary>Wheat, rye, barley and oats, which the rule lists as one item.</summary>
    Cereals,
    Crustaceans,
    Eggs,
    Fish,
    Peanuts,
    Soy,
    Milk,
    Almonds,
    Hazelnuts,
    CashewNuts,
    BrazilNuts,
    Macadamias,
    Walnuts,
    Pecans,
    Pistachios,
    PineNuts,
    Chestnuts,
}
