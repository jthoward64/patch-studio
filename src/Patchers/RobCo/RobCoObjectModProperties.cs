// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using System.Text.RegularExpressions;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.RobCo;

/// <summary>
/// An object mod's properties as RobCo changes them (object_omod.cpp): <c>removeOModPropertiesForm</c>, <c>removeOModPropertiesVP</c> and
/// <c>removeOModProperties</c> drop every property naming a form or target (1475-1552), then <c>oModPropertiesToAdd</c> entries
/// <c>name~type~op~value[~value2]</c> add one each (1554-1699). Names resolve by the mod's target (utility.cpp:102-149).
/// </summary>
internal static partial class RobCoObjectModProperties
{
    public const string Add = "oModPropertiesToAdd";

    public static readonly IReadOnlyList<string> Targets = ["WeaponModification", "ArmorModification", "NpcModification"];

    public static readonly ObjectModPropertyKeys Keys = new(Add, Entry, Remove);

    /// <summary>The keyword list keys, sharing the property lists: a keyword added is a <c>keywords</c> property.</summary>
    public static readonly KeywordKeys KeywordKeys = new(Add, "removeOModPropertiesForm", "keywords~form~add~{0}");

    /// <summary>A line's changes for each target type, and its entries that change anything else, kept as written.</summary>
    public static (IReadOnlyDictionary<string, IReadOnlyList<Change>> ByTarget, IReadOnlyList<Change> Others) Read(RobCoLineReader line)
    {
        // a form that does not resolve is skipped (1484-1497)
        List<Change> byForm =
        [
            .. line.Forms("removeOModPropertiesForm").Select(f => new DropObjectModProperties(null, f)),
            .. line.Forms("removeOModPropertiesVP").Select(f => new DropObjectModProperties(null, f, Pair: true)),
        ];
        var entries = Entries(line.Text.Raw(Add)).ToList();
        var byTarget = Targets.ToDictionary(t => t, t => (IReadOnlyList<Change>)[.. byForm, .. Named(line, t), .. entries.Select(e => Change(e, t, line.Modlist)).OfType<Change>()]);
        var unread = entries.Where(e => Targets.All(t => Change(e, t, line.Modlist) is null)).ToList();
        return (byTarget, unread.Count > 0 ? [new FrameworkAction(RobCoFramework.Id, Add, string.Join(',', unread))] : []);
    }

    /// <summary>Whether a mod of any target has a property RobCo knows by the name.</summary>
    public static bool Known(string name) => Targets.Any(t => Ids(t).ContainsKey(name));

    // a name the target does not take is skipped (1498-1505)
    private static IEnumerable<Change> Named(RobCoLineReader line, string target) =>
        line.Text.List("removeOModProperties").Select(n => Ids(target).TryGetValue(n, out var id) ? line.Modlist.ObjectModPropertyName(target, id) : null)
            .OfType<string>().Distinct(StringComparer.Ordinal).Select(n => new DropObjectModProperties(n));

    // a keyword added is the mod's keyword; anything this cannot read is null
    private static Change? Change(string entry, string target, IModlistContext modlist)
    {
        if (Parse(entry, target, modlist) is not { } property)
        {
            return null;
        }
        return property is { Name: "Keywords", Type: ObjectModValueType.FormInt, Function: ObjectModFunction.Add, Form: { } form }
            ? modlist.KeywordEditorId(form) is not null ? new AddKeyword(new KeywordForm(form)) : null
            : new AddObjectModProperty(property);
    }

    private static ObjectModProperty? Parse(string entry, string target, IModlistContext modlist)
    {
        var parts = entry.Split('~').Select(p => p.Trim()).ToArray();
        if (parts.Length < 4 || !Ids(target).TryGetValue(parts[0], out var id) || modlist.ObjectModPropertyName(target, id) is not { } name)
        {
            return null;
        }
        var op = parts[2].ToUpperInvariant();
        var type = parts[1].ToUpperInvariant() switch
        {
            "FLOAT" => ObjectModValueType.Number,
            "INT" or "INTEGER" => ObjectModValueType.WholeNumber,
            "BOOL" => ObjectModValueType.Bool,
            "ENUM" => ObjectModValueType.Enum,
            "FORM" => ObjectModValueType.FormInt,
            "FORMINT" or "FORMIDINT" when parts.Length >= 5 => ObjectModValueType.FormInt,
            "PAIR" when parts.Length >= 5 => ObjectModValueType.FormFloat,
            _ => (ObjectModValueType?)null,
        };
        ObjectModFunction? function = (type, op) switch
        {
            (null, _) => null,
            (ObjectModValueType.Bool or ObjectModValueType.Enum, "SET") => ObjectModFunction.Set,
            (ObjectModValueType.Bool or ObjectModValueType.Enum, _) => null,
            (_, "SET") => ObjectModFunction.Set,
            (_, "ADD") => ObjectModFunction.Add,
            (ObjectModValueType.FormInt, "REM" or "REMOVE") => ObjectModFunction.Remove,
            (ObjectModValueType.FormInt, _) => null,
            (_, "MUL" or "MULT" or "MULTIPLY" or "REM" or "REMOVE") => ObjectModFunction.MultAndAdd,
            _ => null,
        };
        if (type is not { } kind || function is not { } how)
        {
            return null;
        }
        // rem is stored as a multiply by nothing
        var removes = op is "REM" or "REMOVE" && kind is not ObjectModValueType.FormInt;
        return kind switch
        {
            ObjectModValueType.Number => CNumbers.Stof(parts[3]).Value is { } value
                ? new ObjectModProperty(name, kind, how, removes ? 0 : value, removes || parts.Length < 5 ? 0 : CNumbers.Stof(parts[4]).Value ?? 0)
                : null,
            ObjectModValueType.WholeNumber or ObjectModValueType.Bool or ObjectModValueType.Enum => CNumbers.Stoi(parts[3]).Value is { } whole
                ? new ObjectModProperty(name, kind, how, removes ? 0 : kind == ObjectModValueType.Bool ? (whole != 0 ? 1 : 0) : whole, removes || parts.Length < 5 || kind != ObjectModValueType.WholeNumber ? 0 : CNumbers.Stoi(parts[4]).Value ?? 0)
                : null,
            ObjectModValueType.FormInt => RobCoForms.Resolve(parts[3], modlist) is { } form ? new ObjectModProperty(name, kind, how, 0, 0, form) : null,
            _ => RobCoForms.Resolve(parts[3], modlist) is { } pairForm && CNumbers.Stof(parts[4]).Value is { } pairValue ? new ObjectModProperty(name, kind, how, pairValue, 0, pairForm) : null,
        };
    }

    private static string? Entry(IModlistContext modlist, IRecordContext target, ObjectModProperty property)
    {
        if (RobCoName(modlist, target.RecordType, property.Name) is not { } name || !Writable(property))
        {
            return null;
        }
        static string Number(double value) => value.ToString("R", CultureInfo.InvariantCulture);
        string Values() => property.Value2 == 0 ? Number(property.Value) : $"{Number(property.Value)}~{Number(property.Value2)}";
        return (property.Type, property.Function) switch
        {
            (ObjectModValueType.Number, _) => $"{name}~float~{Op(property.Function)}~{Values()}",
            (ObjectModValueType.WholeNumber, _) => $"{name}~int~{Op(property.Function)}~{Values()}",
            (ObjectModValueType.Bool, ObjectModFunction.Set) => $"{name}~bool~set~{Number(property.Value)}",
            (ObjectModValueType.Enum, ObjectModFunction.Set) => $"{name}~enum~set~{Number(property.Value)}",
            // the whole number paired with a form is not kept at runtime (1640-1650)
            (ObjectModValueType.FormInt, ObjectModFunction.Set or ObjectModFunction.Add or ObjectModFunction.Remove) when property is { Value: 0, Form: { } form } =>
                $"{name}~form~{Op(property.Function)}~{FormRefs.Pipe(form)}",
            (ObjectModValueType.FormFloat, ObjectModFunction.Set or ObjectModFunction.Add) when property.Form is { } pairForm =>
                $"{name}~pair~{Op(property.Function)}~{FormRefs.Pipe(pairForm)}~{Number(property.Value)}",
            _ => null,
        };
    }

    // the one list entry that takes off just this property, when there is one (1475-1552)
    private static (string Key, string Entry)? Remove(IModlistContext modlist, IRecordContext target, ObjectModProperty property)
    {
        var properties = target.ObjectModProperties ?? [];
        var writable = Writable(property);
        if (writable && property is { Type: ObjectModValueType.FormInt, Form: { } form } && properties.Count(p => p.Type == ObjectModValueType.FormInt && p.Form == form) == 1 && !target.Keywords.Contains(form))
        {
            return ("removeOModPropertiesForm", FormRefs.Pipe(form));
        }
        if (writable && property is { Type: ObjectModValueType.FormFloat, Form: { } pairForm } && properties.Count(p => p.Type == ObjectModValueType.FormFloat && p.Form == pairForm) == 1)
        {
            return ("removeOModPropertiesVP", FormRefs.Pipe(pairForm));
        }
        return property.Name != "Keywords" && properties.Count(p => p.Name == property.Name) == 1 && RobCoName(modlist, target.RecordType, property.Name) is { } name
            ? ("removeOModProperties", name)
            : null;
    }

    private static bool Writable(ObjectModProperty property) => property.Form is not { } form || FormRefs.Writable(form, RuleLineWriter.Separators);

    private static string Op(ObjectModFunction function) => function switch
    {
        ObjectModFunction.Add => "add",
        ObjectModFunction.MultAndAdd => "mul",
        ObjectModFunction.Remove => "rem",
        _ => "set",
    };

    private static string? RobCoName(IModlistContext modlist, string target, string name) =>
        modlist.ObjectModPropertyId(target, name) is { } id ? Ids(target).FirstOrDefault(n => n.Value == id).Key : null;

    // form,int and formid,float are joined before the list splits on commas (315-333)
    private static IEnumerable<string> Entries(string? raw) => raw is null
        ? []
        : PairType().Replace(FormInt().Replace(raw, "formint"), "pair").Split(',').Select(e => e.Trim()).Where(e => e.Length > 0);

    private static Dictionary<string, int> Ids(string target) => target switch
    {
        "ArmorModification" => ArmorIds,
        "NpcModification" => NpcIds,
        _ => WeaponIds,
    };

    // utility.cpp:107-145, matched ignoring case as the patcher lower-cases names first
    private static readonly Dictionary<string, int> WeaponIds = Table(
        "speed 0,reach 1,minrange 2,maxrange 3,attackdelaysec 4,outrangedamagemult 6,secondarydamage 7,criticalchargebonus 8,hitbehavior 9,rank 10,"
        + "ammocapacity 12,type 15,playeronly 16,npcuseammo 17,charge 18,crime 19,fixedrange 20,effectondeath 21,alternaterumble 22,nonhostile 23,"
        + "ignoreresist 24,automatic 25,cantdrop 26,nonplayable 27,attackdamage 28,value 29,weight 30,keywords 31,aimmodelminconedegrees 33,"
        + "aimmodelmaxconedegrees 34,aimmodelconeincreasepershot 35,aimmodelconedecreasepersec 36,aimmodelconedecreasedelayms 37,"
        + "aimmodelconesneakmultiplier 38,aimmodelrecoildiminishspringforce 39,aimmodelrecoildiminishsightsmult 40,aimmodelrecoilmaxdegpershot 41,"
        + "aimmodelrecoilmindegpershot 42,aimmodelrecoilhipmult 43,aimmodelrecoilshotsforrunaway 44,aimmodelrecoilarcdeg 45,"
        + "aimmodelrecoilarcrotatedeg 46,aimmodelconeironsightsmultiplier 47,hasscope 48,fovmult 49,fireseconds 50,numprojectiles 51,attacksound 52,"
        + "attacksound2d 53,attackloop 54,attackfailsound 55,idlesound 56,equipsound 57,unequipsound 58,soundlevel 59,impactdataset 60,ammo 61,"
        + "effect 62,enchantments 65,aimmodelbasestability 66,zoomdata 67,zoomoverlay 68,zoomis 69,cameraoffsetx 70,cameraoffsety 71,cameraoffsetz 72,"
        + "equipslot 73,soundlevelmult 74,npcaddammolist 75,reloadspeed 76,damagetypes 77,damagetypevalues 77,accuracybonus 78,"
        + "attackactionpointcost 79,rangedoverrideprojectile 80,overrideprojectile 80,boltaction 81,staggervalue 82,sightedtransitionseconds 83,"
        + "fullpowerseconds 84,holdinputtopower 85,repeatablesinglefire 86,minpowerpershot 87,colorremappingindex 88,criticaldamagemult 90,"
        + "fastequipsound 91,disableshells 92,chargeattack 93,actorvalues 94");

    private static readonly Dictionary<string, int> ArmorIds = Table(
        "blockbashimpactdata 1,blockbashmaterial 2,keywords 3,weight 4,value 5,rating 6,index 7,damagetypes 9,damagetypevalues 9,actorvalues 10,"
        + "health 11,colorremappingindex 12,materialswaps 13");

    private static readonly Dictionary<string, int> NpcIds = Table("forcedinventory 1,sxpoffset 2,enchantments 3,colorremappingindex 4,materialswaps 5");

    private static Dictionary<string, int> Table(string pairs) =>
        pairs.Split(',').Select(p => p.Split(' ')).ToDictionary(p => p[0], p => int.Parse(p[1], CultureInfo.InvariantCulture), StringComparer.OrdinalIgnoreCase);

    [GeneratedRegex(@"form\s*,\s*int", RegexOptions.IgnoreCase)]
    private static partial Regex FormInt();

    [GeneratedRegex(@"form(?:id)?\s*,\s*float", RegexOptions.IgnoreCase)]
    private static partial Regex PairType();
}
