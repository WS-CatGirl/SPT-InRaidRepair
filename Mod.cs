// SPDX-License-Identifier: MIT
// SPDX-FileCopyrightText: 2026 WS-CatGirl（路边一只萝莉控芙芙）

using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Spt.Mod;

namespace InRaidRepair;

/// <summary>
/// Minimal server-side shell.
///
/// SPT 4.1.6's ModLoader discovers the single <see cref="IModMetadata"/> implementation, instantiates it
/// with <see cref="Activator.CreateInstance(Type)"/> and validates ModGuid / Name / Author / License.
/// All gameplay of this mod runs in the BepInEx client plugin; the server only reports that it loaded,
/// so it never edits item templates, profiles, traders or server routes.
/// </summary>
[Injectable(InjectionType.Singleton, OnLoadOrder.PostLoad)]
public class InRaidRepairMod : IOnLoad
{
    private readonly ISptLogger<InRaidRepairMod> _logger;

    public InRaidRepairMod(ISptLogger<InRaidRepairMod> logger)
    {
        _logger = logger;
    }

    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        _logger.Info("[InRaidRepair] Server mod loaded. Gameplay is client-side; no profile, item template or trader data is modified.");
        return Task.CompletedTask;
    }
}

/// <summary>
/// SPT 4.1.6 does not read package.json: the loader uses this metadata class instead.
/// </summary>
public class InRaidRepairMetadata : IModMetadata
{
    public string ModGuid { get; init; } = "com.whitesocks.inraidrepair";
    public string Name { get; init; } = "InRaidRepair";
    public string Author { get; init; } = "WS-CatGirl（路边一只萝莉控芙芙）<whitesocks_crs@outlook.com>";
    public List<string> Contributors { get; init; } = [];
    public SemanticVersioning.Version Version { get; init; } = SemanticVersioning.Version.Parse("1.0.0");
    public SemanticVersioning.Range SptVersion { get; init; } = new("~4.1.0");
    public bool HasPrepatcher { get; init; }
    public List<string> Incompatibilities { get; init; } = [];
    public Dictionary<string, SemanticVersioning.Range> ModDependencies { get; init; } = [];
    public string Url { get; init; } = "https://github.com/WS-CatGirl/SPT-InRaidRepair";
    public string License { get; init; } = "MIT";
}
