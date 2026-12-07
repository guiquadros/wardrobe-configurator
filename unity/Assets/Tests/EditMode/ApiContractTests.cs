using NUnit.Framework;
using UnityEngine;
using WardrobeConfigurator.DTO;
using WardrobeConfigurator.Wardrobe;

namespace WardrobeConfigurator.Tests.EditMode
{
    /// <summary>
    /// Contract tests for the JSON exchanged with the Next.js API. They need no server: they check that the
    /// <c>JsonUtility</c> DTOs produce and read the exact shapes documented in
    /// <c>nextjs/app/api/configurations/DESIGN.md</c>.
    /// </summary>
    public sealed class ApiContractTests
    {
        private const string SavedRecordJson =
            "{\"version\":1,\"name\":\"Studio\",\"width\":200,\"height\":240,\"depth\":62,\"finish\":\"walnut\"," +
            "\"accentColor\":\"#39434a\",\"doorStyle\":\"sliding\",\"mirror\":\"full\",\"interiorLayout\":\"shelves\"," +
            "\"drawerCount\":3,\"drawerPosition\":\"middle\",\"id\":\"3f2b\",\"updatedAt\":\"2026-12-07T22:02:01.765Z\"}";

        private WardrobeSpecification _specification;

        [OneTimeSetUp]
        public void LoadSpecification()
        {
            _specification = SpecificationLoader.LoadFromResources();
            Assert.That(_specification, Is.Not.Null);
        }

        [Test]
        public void ConfigurationRequest_UsesTheApiFieldNames()
        {
            var json = JsonUtility.ToJson(new WardrobeConfiguration(_specification.Defaults)
                .ToRequest(_specification.SchemaVersion));

            foreach (var field in new[]
                     {
                         "version", "name", "width", "height", "depth", "finish", "accentColor", "doorStyle", "mirror",
                         "interiorLayout", "drawerCount", "drawerPosition"
                     })
            {
                Assert.That(json, Does.Contain("\"" + field + "\":"), field);
            }

            Assert.That(json, Does.Not.Contain("\"id\""), "The server owns the identifier.");
        }

        [Test]
        public void ToRequest_TrimsTheNameAndCopiesEveryField()
        {
            var configuration = new WardrobeConfiguration(_specification.Defaults)
            {
                Name = "  Hallway  ",
                Width = 240f,
                DrawerCount = 3
            };

            var request = configuration.ToRequest(_specification.SchemaVersion);

            Assert.That(request.Version, Is.EqualTo(_specification.SchemaVersion));
            Assert.That(request.Name, Is.EqualTo("Hallway"));
            Assert.That(request.Width, Is.EqualTo(240f));
            Assert.That(request.DrawerCount, Is.EqualTo(3));
            Assert.That(request.Finish, Is.EqualTo(configuration.Finish));
            Assert.That(request.DrawerPosition, Is.EqualTo(configuration.DrawerPosition));
        }

        [Test]
        public void SavedConfigurationList_ReadsTheListResponse_AndAppliesToTheConfiguration()
        {
            var response = JsonUtility.FromJson<SavedConfigurationList>(
                "{\"configurations\":[" + SavedRecordJson + "]}");
            var configuration = new WardrobeConfiguration(_specification.Defaults);

            Assert.That(response.Configurations, Has.Length.EqualTo(1));
            var saved = response.Configurations[0];
            Assert.That(saved.Id, Is.EqualTo("3f2b"));
            Assert.That(saved.UpdatedAt, Is.EqualTo("2026-12-07T22:02:01.765Z"));

            configuration.Apply(saved);

            Assert.That(configuration.Name, Is.EqualTo("Studio"));
            Assert.That(configuration.Width, Is.EqualTo(200f));
            Assert.That(configuration.Height, Is.EqualTo(240f));
            Assert.That(configuration.Depth, Is.EqualTo(62f));
            Assert.That(configuration.Finish, Is.EqualTo("walnut"));
            Assert.That(configuration.AccentColor, Is.EqualTo("#39434a"));
            Assert.That(configuration.DoorStyle, Is.EqualTo("sliding"));
            Assert.That(configuration.Mirror, Is.EqualTo("full"));
            Assert.That(configuration.InteriorLayout, Is.EqualTo("shelves"));
            Assert.That(configuration.DrawerCount, Is.EqualTo(3));
            Assert.That(configuration.DrawerPosition, Is.EqualTo("middle"));
        }

        [Test]
        public void SavedConfigurationList_ReadsAnEmptyList()
        {
            var response = JsonUtility.FromJson<SavedConfigurationList>("{\"configurations\":[]}");

            Assert.That(response.Configurations, Is.Empty);
        }

        [Test]
        public void SavedConfigurationResponse_ReadsTheCreateAndUpdateResponse()
        {
            var response = JsonUtility.FromJson<SavedConfigurationResponse>(
                "{\"configuration\":" + SavedRecordJson + "}");

            Assert.That(response.Configuration.Id, Is.EqualTo("3f2b"));
            Assert.That(response.Configuration.Name, Is.EqualTo("Studio"));
        }

        [Test]
        public void ApiError_ReadsTheErrorResponse()
        {
            var error = JsonUtility.FromJson<ApiError>("{\"error\":\"Configuration was not found.\"}");

            Assert.That(error.Error, Is.EqualTo("Configuration was not found."));
        }
    }
}
