using ArchUnitNET.Domain;
using ArchUnitNET.Fluent;
using ArchUnitNET.Loader;
using ReelNest.Api.Host;
using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace ReelNest.Api.Tests.Architecture;

/// <summary>The module boundaries of decision 006 (R72-R75): checked here, since one assembly cannot hide a module's types.</summary>
public class ArchitectureTests
{
    public static readonly string[] Modules = ["Discovery", "Acquisition", "Storage", "Accounts", "Profiles"];
    private static readonly string[] SharedParts = ["YtDlp", "Host"];

    private static readonly ArchUnitNET.Domain.Architecture Api =
        new ArchLoader().LoadAssemblies(typeof(Program).Assembly).Build();

    [Fact]
    public void Every_type_lives_in_a_module_or_a_shared_part()
    {
        string[] homes = [.. Modules.Concat(SharedParts).Select(home => $"ReelNest.Api.{home}")];

        var homeless = typeof(Program).Assembly.GetTypes()
            .Where(type => !type.IsDefined(typeof(System.Runtime.CompilerServices.CompilerGeneratedAttribute), false)
                           && !type.IsNested
                           && type.Namespace?.StartsWith("ReelNest.Api", StringComparison.Ordinal) != false)
            .Where(type => !homes.Any(home => type.Namespace == home || type.Namespace!.StartsWith(home + ".", StringComparison.Ordinal)))
            .Select(type => type.FullName)
            .Order(StringComparer.Ordinal);

        Assert.Empty(homeless);
    }

    /// <summary>The code carries the app's name (INFRA-5): a type left under an old namespace would escape the rules above.</summary>
    [Fact]
    public void Every_type_is_under_ReelNest_Api()
    {
        var assembly = typeof(Program).Assembly;

        var outside = assembly.GetTypes()
            .Where(type => !type.IsDefined(typeof(System.Runtime.CompilerServices.CompilerGeneratedAttribute), false)
                           && !type.IsDefined(typeof(System.CodeDom.Compiler.GeneratedCodeAttribute), false)
                           && !type.IsNested
                           && type.Namespace?.StartsWith("ReelNest.Api.", StringComparison.Ordinal) != true)
            .Select(type => type.FullName)
            .Order(StringComparer.Ordinal);

        Assert.Equal("ReelNest.Api", assembly.GetName().Name);
        Assert.Empty(outside);
    }

    [Fact]
    public void Modules_use_each_other_only_through_contracts()
    {
        foreach (var rule in ModuleRules("ReelNest.Api", Modules))
            Assert.True(rule.HasNoViolations(Api), Describe(rule, Api));
    }

    [Fact]
    public void Only_YtDlp_starts_processes()
    {
        var rule = Types().That().DoNotResideInNamespaceOrBelow("ReelNest.Api.YtDlp")
            // Process lives in an assembly not loaded here, so the rule matches the dependency's name.
            .Should().NotDependOnAnyTypesThat().HaveFullNameMatching(@"^System\.Diagnostics\.Process")
            .WithoutRequiringPositiveResults();

        Assert.True(rule.HasNoViolations(Api), Describe(rule, Api));
    }

    [Fact]
    public void YtDlp_depends_on_no_module()
    {
        var rule = Types().That().ResideInNamespaceOrBelow("ReelNest.Api.YtDlp")
            .Should().NotDependOnAny(Types().That().ResideInNamespaceMatching(ModulePattern("ReelNest.Api", Modules)))
            .WithoutRequiringPositiveResults();

        Assert.True(rule.HasNoViolations(Api), Describe(rule, Api));
    }

    [Fact]
    public void The_module_rule_catches_a_module_using_another_modules_internals()
    {
        var samples = new ArchLoader().LoadAssemblies(typeof(ArchitectureTests).Assembly).Build();
        var rules = ModuleRules("ArchitectureSamples", ["Shop", "Stock"]).ToList();

        var failing = rules.Where(rule => !rule.HasNoViolations(samples)).ToList();

        var only = Assert.Single(failing);
        var description = Describe(only, samples);
        Assert.Contains("ArchitectureSamples.Shop.Basket", description);
        Assert.Contains("ArchitectureSamples.Stock.Shelf", description);
        Assert.DoesNotContain("ArchitectureSamples.Shop.Checkout", description);
    }

    /// <summary>For each module: its types use no type of another module outside that module's <c>Contracts</c> namespace (R73).</summary>
    internal static IEnumerable<IArchRule> ModuleRules(string root, string[] modules) =>
        modules.Select(module =>
            (IArchRule)Types().That().ResideInNamespaceOrBelow($"{root}.{module}")
                .Should().NotDependOnAny(Types().That().ResideInNamespaceMatching(
                    $@"^{root}\.(?!{module}(\.|$))({string.Join('|', modules)})(?!\.Contracts(\.|$))(\..*)?$"))
                .WithoutRequiringPositiveResults());

    private static string ModulePattern(string root, string[] modules) =>
        $@"^{root}\.({string.Join('|', modules)})(\..*)?$";

    private static string Describe(IArchRule rule, ArchUnitNET.Domain.Architecture architecture) =>
        string.Join("\n", rule.Evaluate(architecture).Where(result => !result.Passed).Select(result => result.Description));
}
