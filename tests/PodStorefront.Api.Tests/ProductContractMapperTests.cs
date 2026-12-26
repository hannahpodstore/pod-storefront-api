using PodStorefront.Api.Contracts;

namespace PodStorefront.Api.Tests;

public sealed class ProductContractMapperTests
{
    [Fact]
    public void ParseVariantIds_ReturnsPrintifyIdsAsStrings()
    {
        var result = ProductContractMapper.ParseVariantIds("[101,102]");

        Assert.Equal(["101", "102"], result);
    }
}
