using System.Text.Json.Serialization;

namespace PodStorefront.Api.Printify;

public sealed class PrintifyProductsPage
{
    [JsonPropertyName("current_page")]
    public int CurrentPage { get; set; }

    [JsonPropertyName("last_page")]
    public int LastPage { get; set; } = 1;

    [JsonPropertyName("data")]
    public List<PrintifyProduct> Data { get; set; } = [];
}

public sealed class PrintifyProduct
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("title")]
    public string Title { get; set; } = string.Empty;

    [JsonPropertyName("description")]
    public string? Description { get; set; }

    [JsonPropertyName("visible")]
    public bool Visible { get; set; } = true;

    [JsonPropertyName("options")]
    public List<PrintifyOption> Options { get; set; } = [];

    [JsonPropertyName("variants")]
    public List<PrintifyVariant> Variants { get; set; } = [];

    [JsonPropertyName("images")]
    public List<PrintifyMockup> Images { get; set; } = [];
}

public sealed class PrintifyOption
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("values")]
    public List<PrintifyOptionValue> Values { get; set; } = [];
}

public sealed class PrintifyOptionValue
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("title")]
    public string Title { get; set; } = string.Empty;
}

public sealed class PrintifyVariant
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("title")]
    public string Title { get; set; } = string.Empty;

    [JsonPropertyName("price")]
    public int Price { get; set; }

    [JsonPropertyName("is_enabled")]
    public bool IsEnabled { get; set; }

    [JsonPropertyName("options")]
    public List<int> Options { get; set; } = [];
}

public sealed class PrintifyMockup
{
    [JsonPropertyName("mockup_id")]
    public string MockupId { get; set; } = string.Empty;

    [JsonPropertyName("src")]
    public string? SourceUrl { get; set; }

    [JsonPropertyName("variant_ids")]
    public List<int> VariantIds { get; set; } = [];

    [JsonPropertyName("position")]
    public string? Position { get; set; }

    [JsonPropertyName("is_default")]
    public bool IsDefault { get; set; }
}