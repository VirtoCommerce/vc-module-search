using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using VirtoCommerce.Platform.Core.Jobs;
using VirtoCommerce.Platform.Core.PushNotifications;
using VirtoCommerce.Platform.Core.Security;
using VirtoCommerce.SearchModule.Core.BackgroundJobs;
using VirtoCommerce.SearchModule.Core.Model;
using VirtoCommerce.SearchModule.Core.Services;
using VirtoCommerce.SearchModule.Data.Jobs;
using VirtoCommerce.SearchModule.Web;
using VirtoCommerce.SearchModule.Web.Controllers.Api;
using Xunit;

namespace VirtoCommerce.SearchModule.Tests;

[Trait("Category", "Unit")]
public class UnregisteredDocumentTypeTests
{
    private const string UnregisteredType = "UnregisteredType";

    private static readonly IndexDocumentConfiguration[] _documentConfigs = [new() { DocumentType = "Product" }];

    [Fact]
    public async Task GetDocumentIndexAsync_UnregisteredType_ReturnsBadRequestWithoutSearching()
    {
        var searchProvider = new Mock<ISearchProvider>();
        searchProvider
            .Setup(x => x.SearchAsync(It.IsAny<string>(), It.IsAny<SearchRequest>()))
            .ReturnsAsync(new SearchResponse { Documents = [] });
        var controller = CreateIndexationController(searchProvider.Object);

        var response = await controller.GetDocumentIndexAsync(UnregisteredType, "document-1");

        response.Result.Should().BeAssignableTo<IStatusCodeActionResult>()
            .Which.StatusCode.Should().Be(StatusCodes.Status400BadRequest);
        searchProvider.Verify(x => x.SearchAsync(It.IsAny<string>(), It.IsAny<SearchRequest>()), Times.Never);
    }

    [Fact]
    public async Task GetFacetValues_UnregisteredType_ReturnsBadRequestWithoutSearching()
    {
        var searchProvider = new Mock<ISearchProvider>();
        searchProvider
            .Setup(x => x.SearchAsync(It.IsAny<string>(), It.IsAny<SearchRequest>()))
            .ReturnsAsync(new SearchResponse { Aggregations = [] });
        var controller = new IndexFieldSettingController(
            Mock.Of<IIndexFieldSettingService>(),
            Mock.Of<IIndexFieldSettingSearchService>(),
            searchProvider.Object,
            _documentConfigs);

        var response = await controller.GetFacetValues(UnregisteredType, "Brand");

        response.Result.Should().BeAssignableTo<IStatusCodeActionResult>()
            .Which.StatusCode.Should().Be(StatusCodes.Status400BadRequest);
        searchProvider.Verify(x => x.SearchAsync(It.IsAny<string>(), It.IsAny<SearchRequest>()), Times.Never);
    }

    [Fact]
    public async Task SwapIndexAsync_UnregisteredType_ReturnsBadRequestWithoutSwapping()
    {
        var searchProvider = new Mock<ISearchProvider>();
        var swapProvider = searchProvider.As<ISupportIndexSwap>();
        var controller = CreateIndexationController(searchProvider.Object);

        var response = await controller.SwapIndexAsync(new IndexingOptions { DocumentType = UnregisteredType });

        response.Should().BeAssignableTo<IStatusCodeActionResult>()
            .Which.StatusCode.Should().Be(StatusCodes.Status400BadRequest);
        swapProvider.Verify(x => x.SwapIndexAsync(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public void Initialize_DeleteDocumentsJob_IsNotTriggerable()
    {
        var services = new ServiceCollection();

        new Module { Configuration = new ConfigurationBuilder().Build() }.Initialize(services);

        services.Select(x => x.ImplementationInstance)
            .OfType<BackgroundJobDescriptor>()
            .Single(x => x.Name == nameof(DeleteDocumentsJobHandler))
            .Triggerable.Should().BeFalse();
    }

    private static SearchIndexationModuleController CreateIndexationController(ISearchProvider searchProvider)
    {
        return new SearchIndexationModuleController(
            _documentConfigs,
            searchProvider,
            Mock.Of<IIndexingManager>(),
            Mock.Of<IIndexingJobService>(),
            Mock.Of<IUserNameResolver>(),
            Mock.Of<IPushNotificationManager>());
    }
}
