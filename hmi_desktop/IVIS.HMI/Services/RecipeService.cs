using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using IVIS.HMI.Models;

namespace IVIS.HMI.Services;

public sealed class RecipeConfig
{
    [JsonPropertyName("recipe_id")]
    public string RecipeId { get; set; } = "default";

    [JsonPropertyName("name")]
    public string Name { get; set; } = "Default Recipe";

    [JsonPropertyName("description")]
    public string Description { get; set; } = string.Empty;

    [JsonPropertyName("rule_params")]
    public RuleParamsDto RuleParams { get; set; } = new();

    public override string ToString() => Name;
}

public sealed class RecipeService
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    public string RecipesFolder { get; }

    public RecipeService(string recipesFolder)
    {
        RecipesFolder = recipesFolder;
        Directory.CreateDirectory(RecipesFolder);
    }

    public List<RecipeConfig> LoadAllRecipes()
    {
        var list = new List<RecipeConfig>();
        foreach (var file in Directory.EnumerateFiles(RecipesFolder, "*.json").OrderBy(f => f))
        {
            try
            {
                var json = File.ReadAllText(file);
                var cfg = JsonSerializer.Deserialize<RecipeConfig>(json);
                if (cfg is not null) list.Add(cfg);
            }
            catch
            {
                // Skip malformed recipe files gracefully
            }
        }
        return list;
    }

    public void SaveRecipe(RecipeConfig recipe)
    {
        var safeId = string.Concat(recipe.RecipeId.Where(c => char.IsLetterOrDigit(c) || c == '_' || c == '-'));
        if (string.IsNullOrWhiteSpace(safeId)) safeId = "custom_recipe";
        recipe.RecipeId = safeId;

        var path = Path.Combine(RecipesFolder, $"{safeId}.json");
        File.WriteAllText(path, JsonSerializer.Serialize(recipe, JsonOptions));
    }
}
