using Cozinema.Domain.Catalog;

namespace Cozinema.Api.IntegrationTests;

internal static class RecipeStatuses
{
    /// <summary>Takes a new draft to a status, through the ones in between.</summary>
    public static void Move(Recipe recipe, RecipeStatus status)
    {
        if (status == RecipeStatus.Draft)
        {
            return;
        }

        Assert.True(recipe.Submit().IsSuccess);
        if (status == RecipeStatus.Rejected)
        {
            Assert.True(recipe.Reject().IsSuccess);
        }

        if (status is RecipeStatus.Published or RecipeStatus.Archived)
        {
            Assert.True(recipe.Publish().IsSuccess);
        }

        if (status == RecipeStatus.Archived)
        {
            Assert.True(recipe.Archive(hasRevision: false).IsSuccess);
        }

        Assert.Equal(status, recipe.Status);
    }
}
