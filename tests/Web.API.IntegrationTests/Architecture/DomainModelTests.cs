using System.Reflection;
using System.Runtime.CompilerServices;
using SharedKernel;
using Shouldly;

namespace Web.API.IntegrationTests.Architecture;

/// <summary>
/// Executable form of CLAUDE.md §12 "Rich domain, no primitive obsession". These rules cover
/// <c>Domain</c> and <c>Auth.Domain</c>: break one and the build goes red, so the convention
/// survives future PRs instead of living only in prose.
/// </summary>
public sealed class DomainModelTests
{
    private static readonly Assembly[] DomainAssemblies =
    [
        typeof(Domain.SampleEntities.SampleEntity).Assembly,
        typeof(Auth.Domain.Users.User).Assembly,
    ];

    /// <summary>
    /// The ONLY aggregate properties allowed to stay string / Guid. Adding an entry is a
    /// deliberate act and needs a reason; the default answer is "make it a value object".
    /// </summary>
    private static readonly Dictionary<string, string> PrimitiveAllowlist = new(StringComparer.Ordinal)
    {
        ["SampleEntity.Description"] = "Free text whose only rule is a max length: a VO buys no invariant.",
        ["Role.Description"] = "Free text whose only rule is a max length.",
        ["Group.Description"] = "Free text whose only rule is a max length.",
        ["Permission.Description"] = "Free text whose only rule is a max length.",
        ["AuthAuditEvent.Ip"] = "Forensic data: the audit log records whatever arrived, valid or not.",
        ["AuthAuditEvent.UserAgent"] = "Forensic data: the audit log records whatever arrived, valid or not.",
        ["AuthAuditEvent.Detail"] = "Forensic JSON payload, stored as jsonb.",
        ["M2MClient.AllowedScopes"] = "OAuth scope strings in a backing-field primitive collection.",
    };

    private static IEnumerable<Type> DomainTypes() =>
        DomainAssemblies.SelectMany(a => a.GetTypes()).Where(t => !IsCompilerGenerated(t));

    private static IEnumerable<Type> Aggregates() =>
        DomainTypes().Where(t => t.IsClass && !t.IsAbstract && typeof(Entity).IsAssignableFrom(t));

    [Fact]
    public void DomainTypes_Should_NotExposePublicSetters()
    {
        string[] violations =
        [
            .. DomainTypes()
                .SelectMany(t => t.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                    .Where(p => p.SetMethod is { IsPublic: true } && !IsInitOnly(p))
                    .Select(p => $"{t.Name}.{p.Name}")),
        ];

        violations.ShouldBeEmpty(Explain("Estado do domínio muda por métodos de comportamento, não por setters públicos", violations));
    }

    [Fact]
    public void Aggregates_Should_NotHavePublicConstructors()
    {
        string[] violations =
        [
            .. Aggregates()
                .Where(t => t.GetConstructors(BindingFlags.Public | BindingFlags.Instance).Length > 0)
                .Select(t => t.Name),
        ];

        violations.ShouldBeEmpty(Explain("Aggregates nascem por fábrica estática (Create/Register/...), com construtor privado", violations));
    }

    [Fact]
    public void Aggregates_Should_NotExposePrimitiveProperties_OutsideAllowlist()
    {
        string[] violations =
        [
            .. Aggregates()
                .SelectMany(t => t.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                    .Where(p => IsPrimitiveObsession(p.PropertyType))
                    .Select(p => $"{t.Name}.{p.Name}"))
                .Where(name => !PrimitiveAllowlist.ContainsKey(name)),
        ];

        violations.ShouldBeEmpty(Explain(
            "Propriedade de aggregate não pode ser string/Guid: use um id tipado (readonly record struct) " +
            "ou um value object (sealed record com Create → Result<T>). Exceção consciente vai no PrimitiveAllowlist",
            violations));
    }

    [Fact]
    public void PrimitiveAllowlist_Should_NotContainStaleEntries()
    {
        HashSet<string> existing =
        [
            .. Aggregates().SelectMany(t => t
                .GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .Where(p => IsPrimitiveObsession(p.PropertyType))
                .Select(p => $"{t.Name}.{p.Name}")),
        ];

        string[] stale = [.. PrimitiveAllowlist.Keys.Where(k => !existing.Contains(k))];

        stale.ShouldBeEmpty(Explain("Entradas do allowlist que não existem mais (remova-as)", stale));
    }

    [Fact]
    public void StronglyTypedIds_Should_BeReadonlyRecordStructs()
    {
        string[] violations =
        [
            .. AllTypesImplementing(typeof(IStronglyTypedId<,>))
                .Where(t => !t.IsValueType || !t.IsDefined(typeof(IsReadOnlyAttribute)) || !IsRecord(t))
                .Select(t => t.Name),
        ];

        violations.ShouldBeEmpty(Explain("Ids tipados são `readonly record struct X(Guid Value)`", violations));
    }

    [Fact]
    public void ValueObjects_Should_BeSealedRecords_WithPrivateCtor_AndResultFactory()
    {
        string[] violations =
        [
            .. AllTypesImplementing(typeof(IValueObject<>))
                .Where(t => !t.IsSealed
                    || !IsRecord(t)
                    || t.GetConstructors(BindingFlags.Public | BindingFlags.Instance).Length > 0
                    || !HasResultFactory(t))
                .Select(t => t.Name),
        ];

        violations.ShouldBeEmpty(Explain(
            "Value object é `sealed record` com construtor privado e `static Result<T> Create(...)`",
            violations));
    }

    [Fact]
    public void TenantScopedAggregates_Should_ImplementITenantOwned()
    {
        string[] violations =
        [
            .. Aggregates()
                .Where(t => t.GetProperty("TenantId") is { } p
                    && p.PropertyType == typeof(TenantId)
                    && p.Name != "Id"
                    && !typeof(ITenantOwned).IsAssignableFrom(t))
                .Select(t => t.Name),
        ];

        violations.ShouldBeEmpty(Explain(
            "Aggregate com TenantId implementa ITenantOwned — é o contrato que o tenant guard usa",
            violations));
    }

    private static bool IsPrimitiveObsession(Type type)
    {
        Type t = Nullable.GetUnderlyingType(type) ?? type;
        if (t == typeof(string) || t == typeof(Guid))
        {
            return true;
        }

        // IReadOnlyCollection<Guid>, List<string>, ...
        return t.IsGenericType && t.GetGenericArguments().Any(IsPrimitiveObsession);
    }

    private static IEnumerable<Type> AllTypesImplementing(Type openGeneric) =>
        DomainAssemblies.Append(typeof(TenantId).Assembly)
            .SelectMany(a => a.GetTypes())
            .Where(t => !t.IsAbstract && !t.IsInterface && t.GetInterfaces()
                .Any(i => i.IsGenericType && i.GetGenericTypeDefinition() == openGeneric));

    // Records (class or struct) get a compiler-synthesized PrintMembers.
    private static bool IsRecord(Type t) =>
        t.GetMethod("PrintMembers", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public) is not null;

    private static bool HasResultFactory(Type t) =>
        t.GetMethod("Create", BindingFlags.Public | BindingFlags.Static) is { } m
        && m.ReturnType.IsGenericType
        && m.ReturnType.GetGenericTypeDefinition() == typeof(Result<>)
        && m.ReturnType.GetGenericArguments()[0] == t;

    private static bool IsInitOnly(PropertyInfo p) =>
        p.SetMethod!.ReturnParameter.GetRequiredCustomModifiers().Contains(typeof(IsExternalInit));

    private static bool IsCompilerGenerated(Type t) =>
        t.IsDefined(typeof(CompilerGeneratedAttribute)) || t.Name.Contains('<');

    private static string Explain(string rule, IEnumerable<string> violations) =>
        $"{rule}. Violações:{Environment.NewLine}  {string.Join(Environment.NewLine + "  ", violations)}";
}
