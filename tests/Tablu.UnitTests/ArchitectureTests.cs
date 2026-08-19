using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using FluentAssertions;
using Xunit;

namespace Tablu.UnitTests
{
    public class ArchitectureTests
    {
        private static readonly string SolutionRoot = GetSolutionRoot();

        [Fact]
        public void Domain_ShouldNotHaveDependencyOn_OtherProjects()
        {
            // Arrange
            var csprojPath = Path.Combine(SolutionRoot, "src", "Tablu.Domain", "Tablu.Domain.csproj");

            // Act
            var projectReferences = GetProjectReferences(csprojPath);

            // Assert
            projectReferences.Should().BeEmpty("Domain layer must not depend on any other layers");
        }

        [Fact]
        public void Application_ShouldNotHaveDependencyOn_InfrastructureOrApi()
        {
            // Arrange
            var csprojPath = Path.Combine(SolutionRoot, "src", "Tablu.Application", "Tablu.Application.csproj");

            // Act
            var projectReferences = GetProjectReferences(csprojPath);

            // Assert
            projectReferences.Should().NotContain(x => x.Contains("Tablu.Infrastructure"), "Application must not depend on Infrastructure");
            projectReferences.Should().NotContain(x => x.Contains("Tablu.Api"), "Application must not depend on Api");
        }

        [Fact]
        public void Infrastructure_ShouldNotHaveDependencyOn_Api()
        {
            // Arrange
            var csprojPath = Path.Combine(SolutionRoot, "src", "Tablu.Infrastructure", "Tablu.Infrastructure.csproj");

            // Act
            var projectReferences = GetProjectReferences(csprojPath);

            // Assert
            projectReferences.Should().NotContain(x => x.Contains("Tablu.Api"), "Infrastructure must not depend on Api");
        }

        private static string[] GetProjectReferences(string csprojPath)
        {
            if (!File.Exists(csprojPath))
            {
                throw new FileNotFoundException($"Could not find project file at {csprojPath}");
            }

            var doc = XDocument.Load(csprojPath);
            return doc.Descendants("ProjectReference")
                .Select(x => x.Attribute("Include")?.Value ?? string.Empty)
                .Where(x => !string.IsNullOrEmpty(x))
                .ToArray();
        }

        private static string GetSolutionRoot()
        {
            var directory = new DirectoryInfo(Directory.GetCurrentDirectory());
            while (directory != null && !directory.GetFiles("*.sln").Any())
            {
                directory = directory.Parent;
            }
            return directory?.FullName ?? throw new InvalidOperationException("Could not find solution root");
        }
    }
}
