using System;
using System.Collections;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using WardrobeConfigurator.Api;
using WardrobeConfigurator.DTO;
using WardrobeConfigurator.Wardrobe;

namespace WardrobeConfigurator.Tests.PlayMode
{
    /// <summary>
    /// Integration tests for the Next.js configuration API, called through <see cref="ConfigurationsApiClient"/>.
    /// Start the web app first (<c>npm run dev</c> in <c>nextjs/</c>); when the API is unreachable, a console
    /// warning is logged and the whole fixture is reported as ignored. The URL comes from
    /// <see cref="ApiSettings"/>. Each test deletes the designs it creates.
    /// </summary>
    public sealed class ConfigurationsApiIntegrationTests
    {
        private const int ReachabilityTimeoutSeconds = 3;
        private const string NotFoundMessage = "Configuration was not found.";

        private readonly List<string> _createdIds = new();
        private string _apiUrl;
        private ConfigurationsApiClient _client;
        private WardrobeSpecification _specification;

        [OneTimeSetUp]
        public void OneTimeSetUp()
        {
            _apiUrl = ApiSettings.ConfigurationsApiUrl;
            var error = CheckReachable(_apiUrl);
            if (error == null)
            {
                return;
            }

            var message = "Configuration API integration tests skipped: " + _apiUrl + " is not reachable (" + error +
                          "). Start the backend with `npm run dev` in nextjs/ and run the tests again.";
            Debug.LogWarning(message);
            Assert.Ignore(message);
        }

        [SetUp]
        public void SetUp()
        {
            _specification = SpecificationLoader.LoadFromResources();
            Assert.That(_specification, Is.Not.Null);
            _client = new ConfigurationsApiClient(_apiUrl);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            foreach (var id in _createdIds)
            {
                yield return _client.Delete(id, () => { }, _ => { });
            }

            _createdIds.Clear();
        }

        [UnityTest]
        public IEnumerator Create_ReturnsTheStoredDesign_AndTheListContainsIt()
        {
            var request = NewRequest();
            var expectedName = request.Name;
            request.Name = "  " + expectedName + "  ";
            SavedConfiguration created = null;

            yield return Create(request, saved => created = saved);

            Assert.That(created.Id, Is.Not.Empty);
            Assert.That(created.UpdatedAt, Is.Not.Empty);
            Assert.That(created.Name, Is.EqualTo(expectedName), "The server trims the name.");
            Assert.That(created.Width, Is.EqualTo(request.Width));
            Assert.That(created.Height, Is.EqualTo(request.Height));
            Assert.That(created.Depth, Is.EqualTo(request.Depth));
            Assert.That(created.Finish, Is.EqualTo(request.Finish));
            Assert.That(created.AccentColor, Is.EqualTo(request.AccentColor));
            Assert.That(created.DoorStyle, Is.EqualTo(request.DoorStyle));
            Assert.That(created.Mirror, Is.EqualTo(request.Mirror));
            Assert.That(created.InteriorLayout, Is.EqualTo(request.InteriorLayout));
            Assert.That(created.DrawerCount, Is.EqualTo(request.DrawerCount));
            Assert.That(created.DrawerPosition, Is.EqualTo(request.DrawerPosition));

            SavedConfiguration[] listed = null;
            yield return _client.List(configurations => listed = configurations, Fail);

            Assert.That(Array.Exists(listed, saved => saved.Id == created.Id), Is.True);
        }

        [UnityTest]
        public IEnumerator Get_ReturnsTheLatestVersion_AndNotFoundAfterDelete()
        {
            SavedConfiguration created = null;
            yield return Create(NewRequest(), saved => created = saved);

            SavedConfiguration fetched = null;
            yield return _client.Get(created.Id, saved => fetched = saved, Fail);

            Assert.That(fetched.Id, Is.EqualTo(created.Id));
            Assert.That(fetched.Name, Is.EqualTo(created.Name));

            yield return _client.Delete(created.Id, () => { }, Fail);
            _createdIds.Remove(created.Id);
            string error = null;
            yield return _client.Get(created.Id, _ => Assert.Fail("A deleted design was returned."),
                message => error = message);

            Assert.That(error, Is.EqualTo(NotFoundMessage));
        }

        [UnityTest]
        public IEnumerator Update_ReplacesTheFields_KeepsTheId_AndMovesTheDesignToTheTop()
        {
            SavedConfiguration created = null;
            yield return Create(NewRequest(), saved => created = saved);

            var request = NewRequest();
            request.Width = _specification.Dimensions.Width.Max;
            request.Finish = _specification.Finishes[_specification.Finishes.Length - 1].Id;
            request.DrawerCount = 0;
            SavedConfiguration updated = null;
            yield return _client.Update(created.Id, request, saved => updated = saved, Fail);

            Assert.That(updated.Id, Is.EqualTo(created.Id));
            Assert.That(updated.Name, Is.EqualTo(request.Name));
            Assert.That(updated.Width, Is.EqualTo(request.Width));
            Assert.That(updated.Finish, Is.EqualTo(request.Finish));
            Assert.That(updated.DrawerCount, Is.EqualTo(0));
            Assert.That(string.CompareOrdinal(updated.UpdatedAt, created.UpdatedAt), Is.GreaterThanOrEqualTo(0));

            SavedConfiguration[] listed = null;
            yield return _client.List(configurations => listed = configurations, Fail);

            Assert.That(listed[0].Id, Is.EqualTo(created.Id), "The list is ordered by updatedAt, newest first.");
        }

        [UnityTest]
        public IEnumerator Delete_RemovesTheDesign_AndASecondDeleteReturnsNotFound()
        {
            SavedConfiguration created = null;
            yield return Create(NewRequest(), saved => created = saved);

            var deleted = false;
            yield return _client.Delete(created.Id, () => deleted = true, Fail);
            _createdIds.Remove(created.Id);

            Assert.That(deleted, Is.True);

            string error = null;
            yield return _client.Delete(created.Id, () => Assert.Fail("A deleted design was deleted again."),
                message => error = message);

            Assert.That(error, Is.EqualTo(NotFoundMessage));
        }

        [UnityTest]
        public IEnumerator Update_UnknownId_ReturnsNotFound()
        {
            string error = null;
            yield return _client.Update("unknown-" + Guid.NewGuid().ToString("N"), NewRequest(),
                _ => Assert.Fail("An unknown design was updated."), message => error = message);

            Assert.That(error, Is.EqualTo(NotFoundMessage));
        }

        [UnityTest]
        public IEnumerator Create_RejectsValuesOutsideTheRecipeRules()
        {
            var invalidChanges = new (string Reason, Action<ConfigurationRequest> Apply)[]
            {
                ("too many drawers", request => request.DrawerCount = _specification.Limits.MaxDrawerCount + 1),
                ("width below the minimum", request => request.Width = _specification.Dimensions.Width.Min - 1f),
                ("unknown finish", request => request.Finish = "pine"),
                ("blank name", request => request.Name = "   "),
                ("unknown schema version", request => request.Version = _specification.SchemaVersion + 100)
            };

            foreach (var (reason, apply) in invalidChanges)
            {
                var request = NewRequest();
                apply(request);
                string error = null;
                yield return _client.Create(request, saved =>
                {
                    _createdIds.Add(saved.Id);
                    Assert.Fail("The API accepted a request with " + reason + ".");
                }, message => error = message);

                Assert.That(error, Does.Contain("invalid"), reason);
            }
        }

        private ConfigurationRequest NewRequest()
        {
            var configuration = new WardrobeConfiguration(_specification.Defaults)
            {
                Name = "Unity test " + Guid.NewGuid().ToString("N").Substring(0, 8)
            };
            return configuration.ToRequest(_specification.SchemaVersion);
        }

        private IEnumerator Create(ConfigurationRequest request, Action<SavedConfiguration> onCreated)
        {
            SavedConfiguration created = null;
            yield return _client.Create(request, saved => created = saved, Fail);
            _createdIds.Add(created.Id);
            onCreated(created);
        }

        private static void Fail(string error)
        {
            Assert.Fail("The API request failed: " + error);
        }

        /// <summary>
        /// Returns <c>null</c> when the collection URL answers with any HTTP response, or the transport error otherwise.
        /// Uses a blocking <see cref="HttpClient"/> call because <c>[OneTimeSetUp]</c> cannot be a coroutine.
        /// </summary>
        private static string CheckReachable(string url)
        {
            try
            {
                using var httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(ReachabilityTimeoutSeconds) };
                using var response = httpClient.GetAsync(url).GetAwaiter().GetResult();
                return null;
            }
            catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
            {
                return exception.GetBaseException().Message;
            }
        }
    }
}
