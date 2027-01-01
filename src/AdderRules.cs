// Helper plugin of the SAH-10A Adder. It only touches aircraft whose jsonKey is ours:
// 1. radar guided missiles require the right wingtip pod;
// 2. weight: the game puts the balance of the hull into the middle of its solid shape and counts the long blades as part of the hub; both put right;
// 3. skids: they are fixed. The game locks weapons and hides the aiming marks while wheels are down, so off the ground they count as up, at once and without a wheel lever, wheel lamp or voice. The contacts work all the time. Both contacts of one tube break together;
// 4. tail rotor blades turn with the pedals, the slider moves with them; 5. blinking lights;
// 6. weapon names on the screen page and the start-up list; 7. weapons of the Kuznia pack if it is installed; 8. flight recorder BepInEx/adder_flight.csv;
// 9. second chin turret: one mount with two guns. The 20 mm is put away while it is fitted, both guns are tied to the one turret, the sight follows it;
// 10. seen from the cockpit the hull around the crew is switched off; it goes on casting its shadow on the ground.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using BepInEx;
using HarmonyLib;
using NuclearOption.SavedMission;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// what Windows shows under Properties > Details; the version comes from Ver in the plugin class
[assembly: System.Reflection.AssemblyTitle("SAH-10A Adder Rules")]
[assembly: System.Reflection.AssemblyProduct("SAH-10A Adder")]
[assembly: System.Reflection.AssemblyCompany("HoneySelect")]
[assembly: System.Reflection.AssemblyCopyright("Copyright (c) 2026 HoneySelect")]
[assembly: System.Reflection.AssemblyDescription("Helper of the SAH-10A Adder, a helicopter mod for Nuclear Option (BepInEx plugin). Source: https://github.com/HoneyCEP/sah10a-adder")]
[assembly: System.Reflection.AssemblyVersion(AdderRules.Ver)]
[assembly: System.Reflection.AssemblyFileVersion(AdderRules.Ver)]

[BepInPlugin("sah10a.adder.rules", "SAH-10A Adder Rules", AdderRules.Ver)]
public class AdderRules : BaseUnityPlugin
{
    internal const string Ver = "0.0.17";
    public const string Key = "SAH10A_Adder", Second = "SAH10A_M28", Pod = "SAH10A_RadarPod";
    internal static BepInEx.Logging.ManualLogSource Log;
    static BepInEx.Configuration.ConfigEntry<bool> guests, recorder;
    static readonly FieldInfo fSelectors = AccessTools.Field(typeof(LoadoutSelector), "weaponSelectors"), fSelAircraft = AccessTools.Field(typeof(LoadoutSelector), "aircraft"), fManAircraft = AccessTools.Field(typeof(WeaponManager), "aircraft");
    static readonly FieldInfo fPage = AccessTools.Field(typeof(PylonIndicator), "attachedAircraft"), fBoot = AccessTools.Field(typeof(BootHandler), "aircraft"), fThrust = AccessTools.Field(typeof(DuctedFan), "currentThrust"), fMaxThrust = AccessTools.Field(typeof(DuctedFan), "maxThrust"), fRpmLimit = AccessTools.Field(typeof(DuctedFan), "rpmThreshold");
    static readonly FieldInfo fTacCraft = AccessTools.Field(typeof(TacScreen), "aircraft"), fTacSize = AccessTools.Field(typeof(TacScreen), "displaySize"), fTacCone = AccessTools.Field(typeof(TacScreen), "radarCone"), fTacLine = AccessTools.Field(typeof(TacScreen), "scanLine"), fTacOn = AccessTools.Field(typeof(TacScreen), "radarOn");
    static readonly FieldInfo fLampCraft = AccessTools.Field(typeof(GearIndicator), "aircraft"), fLamp = AccessTools.Field(typeof(GearIndicator), "gearIcon"), fBrakeLamp = AccessTools.Field(typeof(GearIndicator), "brakeIcon"), fLampText = AccessTools.Field(typeof(GearIndicator), "lowerGearText"), fPanelCraft = AccessTools.Field(typeof(SystemStatusDisplay), "aircraft"), fLegCraft = AccessTools.Field(typeof(LandingGear), "aircraft"), fFold = AccessTools.Field(typeof(LandingGear), "foldAmount");
    static readonly FieldInfo[] fPanel = { AccessTools.Field(typeof(SystemStatusDisplay), "systemGearImg"), AccessTools.Field(typeof(SystemStatusDisplay), "systemGearTxt") };
    static readonly MethodInfo mBreak = AccessTools.Method(typeof(LandingGear), "BreakWheel");

    void Awake()
    {
        Log = Logger; var h = new Harmony("sah10a.adder.rules");
        Do(h, typeof(Hardpoint), "SpawnMount", null, nameof(Rail));
        Do(h, typeof(Aircraft), "SetCockpitRenderers", null, nameof(HullShadow));
        Do(h, typeof(Hardpoint), "SpawnMount", nameof(ChinOff), nameof(ChinOn)); Do(h, typeof(Hardpoint), "RemoveMount", null, nameof(ChinBack)); Do(h, typeof(WeaponManager), "SetActiveStation", null, nameof(Hold)); Do(h, typeof(WeaponMount), "Initialize", null, nameof(Title));
        guests = Config.Bind("Weapons of other packs", "Enabled", true, "Offer weapons of the Kuznia Arsenal pack on the Adder if that pack is installed. In multiplayer everybody needs the same setting.");
        recorder = Config.Bind("Test", "Flight recorder", false, "Write BepInEx/adder_flight.csv while you fly the Adder.");
        Do(h, typeof(LoadoutSelector), "UpdateWeapons", nameof(Hangar), null); Do(h, typeof(LoadoutSelector), "SaveDefaults", nameof(Hangar), null);
        Do(h, typeof(WeaponChecker), "VetLoadout", nameof(Vet), null); Do(h, typeof(WeaponManager), "SelectAIAircraftWeapons", null, nameof(Computer)); Do(h, typeof(WeaponManager), "SpawnWeapons", nameof(Spawn), null);
        Do(h, typeof(Aircraft), "SetComplexPhysics", null, nameof(Balance)); Do(h, typeof(Aircraft), "FixedUpdate", null, nameof(Step));
        Do(h, typeof(DuctedFan), "OnEnable", null, nameof(TailForce)); Do(h, typeof(DuctedFan), "FixedUpdate", nameof(AntiTorque), null);
        var lever = AccessTools.Method(typeof(Aircraft), "SetGear", new[] { typeof(bool) }); if (lever != null) h.Patch(lever, new HarmonyMethod(typeof(AdderRules), nameof(Lever))); else Log.LogWarning("the game has changed: no wheel lever");
        Do(h, typeof(Aircraft), "GearStateChanged", nameof(AtOnce), null); Do(h, typeof(LandingGear), "LandingGear_OnSetGear", null, nameof(Contacts));
        if (fLampCraft != null && fLamp != null && fBrakeLamp != null && fLampText != null) Do(h, typeof(GearIndicator), "Refresh", nameof(NoLamp), null); if (fPanelCraft != null) Do(h, typeof(SystemStatusDisplay), "OnSetGear", null, nameof(NoLine));
        if (fPage != null) Do(h, typeof(PylonIndicator), "UpdateImages", null, nameof(Page)); if (fBoot != null) Do(h, typeof(BootHandler), "OnThrottleInit", null, nameof(Boot));
        Do(h, typeof(Turret), "FixedUpdate", nameof(GroundLimit), null);
        Do(h, typeof(CockpitWarningLights), "CockpitWarningLight_OnInitialize", null, nameof(FitWarnings));
        Do(h, typeof(TacScreen), "Initialize", null, nameof(TacInit));
        Do(h, typeof(TacScreen), "Update", nameof(TacTick), null);
        Do(h, typeof(TacScreen), "OnDestroy", nameof(TacStop), null);
        Do(h, typeof(SystemIcons), "Initialize", null, nameof(WatchIcons));
        Do(h, typeof(SystemIcons), "OnSetRadar", nameof(IconRadar), null);
        Do(h, typeof(PylonIndicator), "Start", null, nameof(WatchPage));
        if (fThrust == null || fMaxThrust == null) Log.LogWarning("the game has changed: tail blades stay straight");
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += (a, b) => { try { if (guests.Value) Hang(); } catch (Exception e) { Log.LogWarning("weapons of other packs: " + e.Message); } };
    }
    // ---- 10. the game hides the whole hull shell around the crew in the cockpit view, and with it its shadow.
    // Shells that cast a shadow stay on as shadow only; outside everything is as the game leaves it. Glass casts none and stays off.
    static void HullShadow(Aircraft __instance, bool enabled, Renderer[] ___exteriorRenderers)
    {
        if (!Ours(__instance) || ___exteriorRenderers == null) return;
        foreach (var r in ___exteriorRenderers)
        {
            if (r == null || r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.Off) continue;
            r.shadowCastingMode = enabled ? UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly : UnityEngine.Rendering.ShadowCastingMode.On;
            if (enabled) r.enabled = true;
        }
    }
    static Material railMetal;
    static void Rail(Hardpoint __instance, Aircraft aircraft, Loadout.Mount mount, GameObject __result)
    {
        if(!Ours(aircraft) || !__result || mount.WeaponMount==null || mount.MountType==MountType.Empty || !__instance.transform.name.StartsWith("pylon_")) return;
        if(!railMetal) railMetal=Parts<MeshRenderer>(aircraft).SelectMany(r=>r.sharedMaterials).FirstOrDefault(m=>m && m.name.StartsWith("adder_parts"));
        AdderMounts.AdderRails.CleanWings(Parts<MeshFilter>(aircraft)); // also covers the hangar preview
        AdderMounts.AdderRails.Fit(__instance.transform,__result,mount.WeaponMount.jsonKey,railMetal);
        if(!railMetal) Log.LogWarning("No Adder rail material at "+__instance.transform.name);
    }
    static void Do(Harmony h, Type t, string m, string pre, string post)
    {
        try
        {
            var g = AccessTools.DeclaredMethod(t, m); if (g == null) { Log.LogWarning("the game has changed: no " + t.Name + "." + m); return; }
            h.Patch(g, pre == null ? null : new HarmonyMethod(typeof(AdderRules), pre), post == null ? null : new HarmonyMethod(typeof(AdderRules), post)); Log.LogInfo("active: " + t.Name + "." + m);
        }
        catch (Exception e) { Log.LogWarning(m + " not active: " + e.Message); }
    }
    internal static bool Ours(Aircraft a) => a != null && a.definition != null && a.definition.jsonKey == Key;

    // ---- 1. radar guided missiles only with the radar pod on
    static readonly Dictionary<WeaponMount, bool> known = new Dictionary<WeaponMount, bool>();
    public static bool Radar(WeaponMount m)
    {
        if (m == null || m.jsonKey == Pod) return false; if (known.TryGetValue(m, out var r)) return r;
        var w = m.info != null ? m.info.weaponPrefab : null; return known[m] = w != null && w.GetComponentInChildren<ARHSeeker>(true) != null;
    }
    static bool IsPod(WeaponMount m) => m != null && m.jsonKey == Pod;
    // without the pod: takes the radar guided missiles out of a list of loads; tells how many
    public static int Strip(Loadout l)
    {
        if (l == null || l.mounts == null || l.mounts.Any(q => IsPod(q.WeaponMount))) return 0; int n = 0; for (int i = 0; i < l.mounts.Count; i++) if (Radar(l.mounts[i].WeaponMount)) { l.mounts[i] = Loadout.Mount.Empty; n++; }
        return n;
    }
    static void Hangar(LoadoutSelector __instance)
    {
        try { if (!Ours(fSelAircraft.GetValue(__instance) as Aircraft)) return; var s = fSelectors.GetValue(__instance) as List<WeaponSelector>; if (s == null || s.Any(q => IsPod(q.GetValue()))) return; foreach (var q in s) if (Radar(q.GetValue())) q.SetValue(null); }
        catch (Exception e) { Log.LogWarning("radar rule in the hangar: " + e.Message); }
    }
    static void Vet(AircraftDefinition definition, Loadout requestedLoadout) { if (definition != null && definition.jsonKey == Key) { int n = Strip(requestedLoadout); if (n > 0) Log.LogInfo("asked for " + n + " radar guided loads without the radar pod: refused"); } }
    static void Spawn(WeaponManager __instance) { var a = fManAircraft.GetValue(__instance) as Aircraft; if (Ours(a)) Strip(a.loadout); }
    // the computer's pilots: with radar guided missiles half of them take the pod too, the others lose the missiles
    static void Computer(WeaponManager __instance, ref Loadout __result)
    {
        if (!Ours(fManAircraft.GetValue(__instance) as Aircraft) || __result == null || __result.mounts == null || !__result.mounts.Any(q => Radar(q.WeaponMount))) return;
        if (UnityEngine.Random.value < .5f && __result.mounts.Count > 4 && __instance.hardpointSets.Length > 4) { var pod = __instance.hardpointSets[4].weaponOptions.FirstOrDefault(IsPod); if (pod != null) __result.mounts[4] = new Loadout.Mount(pod); }
        Strip(__result);
    }

    // Radar altitude is measured from the skids. Ease both chin guns up
    // before contact, including when a previously depressed gun stops tracking.
    internal static float ChinLimit(float height) =>
        Mathf.Lerp(-10f, -50f, Mathf.InverseLerp(.25f, 1.25f, height));
    static void GroundLimit(Unit ___attachedUnit, ref float ___minElevation,
        ref float ___elevationAngle, Transform ___elevationTransform)
    {
        if (!(___attachedUnit is Aircraft a) || !Ours(a) || ___elevationTransform == null) return;
        ___minElevation = ChinLimit(a.radarAlt);
        // Initial Unity Euler angles can wrap a raised muzzle to 346..360.
        float angle = Mathf.DeltaAngle(0f, ___elevationAngle);
        if (angle <= -___minElevation) return;
        ___elevationAngle = -___minElevation;
        ___elevationTransform.localEulerAngles = new Vector3(___elevationAngle, 0f, 0f);
    }

    // ---- 9. second chin turret
    public struct Kept { public Weapon[] w; public Turret[] t; }
    static readonly FieldInfo fStations = AccessTools.Field(typeof(Turret), "weaponStations"), fCritical = AccessTools.Field(typeof(Turret), "criticalParts");
    static readonly MethodInfo mPart = AccessTools.Method(typeof(Turret), "RegisterPart");
    static bool Chin(Hardpoint h) => h != null && h.transform != null && h.transform.name == "gunMount";
    static bool IsSecond(Loadout.Mount m) => m.MountType != MountType.Empty && m.WeaponMount != null && m.WeaponMount.jsonKey == Second;
    // the 20 mm belongs to the craft and would be loaded with whatever is chosen: keep it out while the second turret goes on
    static void ChinOff(Hardpoint __instance, Aircraft aircraft, Loadout.Mount mount, out Kept __state)
    {
        __state = default; if (!Ours(aircraft) || !Chin(__instance) || !IsSecond(mount)) return;
        __state.w = __instance.BuiltInWeapons; __state.t = __instance.BuiltInTurrets; __instance.BuiltInWeapons = new Weapon[0]; __instance.BuiltInTurrets = new Turret[0];
    }
    static void ChinOn(Hardpoint __instance, Aircraft aircraft, Loadout.Mount mount, GameObject __result, Kept __state)
    {
        if (__state.w != null) { __instance.BuiltInWeapons = __state.w; __instance.BuiltInTurrets = __state.t; }
        if (!Ours(aircraft) || !Chin(__instance)) return;
        try
        {
            bool second = __state.w != null && __result != null; Turret t = second ? __result.GetComponentInChildren<Turret>(true) : null; Show(__instance, aircraft, t); if (t == null) return;
            var guns = __result.GetComponentsInChildren<Gun>(true); var l = new List<WeaponStation>();
            foreach (var g in guns) foreach (var s in aircraft.weaponStations) if (s.Weapons.Contains(g) && !l.Contains(s)) { l.Add(s); if (!s.Turrets.Contains(t)) s.AssignTurret(t); }
            if (fStations != null && l.Count > 0) fStations.SetValue(t, l.ToArray());
            if (fCritical != null && mPart != null && __instance.part != null) { fCritical.SetValue(t, new[] { __instance.part }); mPart.Invoke(t, new object[] { __instance.part }); }
            Log.LogInfo("second chin turret: guns " + guns.Length + ", stations " + l.Count + " (" + string.Join(", ", l.Select(q => q.WeaponInfo != null ? q.WeaponInfo.shortName : "?")) + ")");
        }
        catch (Exception e) { Log.LogWarning("second chin turret: " + e); }
    }
    static void ChinBack(Hardpoint __instance)
    {
        try { if (Chin(__instance) && __instance.part != null && __instance.part.parentUnit is Aircraft a && Ours(a)) Show(__instance, a, null); } catch (Exception e) { Log.LogWarning("chin gun back: " + e.Message); }
    }
    // shows the 20 mm, or puts it away and lets the sight in the nose follow the second turret
    static void Show(Hardpoint h, Aircraft a, Turret t)
    {
        foreach (var r in Parts<Renderer>(a)) if (r.name.Contains("_gun_turn") || r.name.Contains("_gun_tilt") || r.name.Contains("_gun_spin")) r.forceRenderingOff = t != null;
        var own = h.BuiltInTurrets != null && h.BuiltInTurrets.Length > 0 ? h.BuiltInTurrets[0] : null; var guns = t == null ? null : t.transform.Find("m28_guns"); if (own == null) return;
        foreach (var c in Parts<UnityEngine.Animations.RotationConstraint>(a))
        {
            var to = c.name == "sightTurn" ? (t != null ? t.transform : own.transform) : c.name == "sightTilt" ? (guns != null ? guns : own.transform.Find("gun")) : null;
            if (to != null && c.sourceCount > 0) c.SetSource(0, new UnityEngine.Animations.ConstraintSource { sourceTransform = to, weight = 1f });
        }
    }
    // the game takes the look of the pilot from every gun that is not chosen, also when the same turret carries the chosen one: give it back
    static void Hold(WeaponManager __instance)
    {
        var a = fManAircraft.GetValue(__instance) as Aircraft; if (!Ours(a) || a.Player == null || __instance.currentWeaponStation == null) return;
        foreach (var t in __instance.currentWeaponStation.Turrets) if (t != null) t.SetManual(true);
    }
    static void Title(WeaponMount __instance) { if (__instance.jsonKey == Second) __instance.mountName = "12.7mm Rotary + 40mm Launcher"; }

    // ---- crafts in the air
    internal class Craft { public Aircraft a; public bool mine; public AdderShow show; public int tick; public RotorShaft mast; public readonly List<LandingGear> legs = new List<LandingGear>(); public bool breaking; }
    static readonly Dictionary<Aircraft, Craft> all = new Dictionary<Aircraft, Craft>();
    static Craft Of(Aircraft a)
    {
        if (a == null) return null; if (all.TryGetValue(a, out var c)) return c; if (!Ours(a)) return null;
        if (all.Count > 50) foreach (var k in all.Keys.Where(k => k == null).ToList()) all.Remove(k);
        c = new Craft { a = a, mast = Parts<RotorShaft>(a).FirstOrDefault() }; c.legs.AddRange(Parts<LandingGear>(a)); var me = c; foreach (var g in c.legs) g.onGearBreak += q => Broke(me, q); return all[a] = c;
    }
    // with full physics every part of the craft stands on its own in the scene, not under the craft: look on each part
    internal static List<T> Parts<T>(Aircraft a) where T : Component
    {
        var l = new List<T>(); var had = new HashSet<T>(); foreach (var c in a.GetComponentsInChildren<T>(true)) if (had.Add(c)) l.Add(c);
        if (a.partLookup != null) foreach (var p in a.partLookup) if (p != null && !p.IsDetached()) foreach (var c in p.GetComponentsInChildren<T>(true)) if (had.Add(c)) l.Add(c); return l;
    }

    // ---- 2. weight
    static void Balance(Aircraft __instance)
    {
        if (!Ours(__instance) || __instance.rb == null) return; var p = __instance.GetComponent<UnitPart>(); if (p == null || p.CenterOfMass == null) return;
        var rb = __instance.rb; var was = rb.centerOfMass; rb.centerOfMass = rb.transform.InverseTransformPoint(p.CenterOfMass.position); Log.LogInfo("hull balance " + was + " -> " + rb.centerOfMass);
        foreach (var q in __instance.partLookup) if (q != null && !q.IsDetached() && q.name == "rotorhub" && q.rb != null && q.rb != rb) { q.rb.inertiaTensor = new Vector3(260f, 420f, 260f); q.rb.inertiaTensorRotation = Quaternion.identity; }
    }

    // ---- 3. skids
    static bool Lever(Aircraft __instance)
    {
        if (!Ours(__instance) || __instance.gearState == LandingGear.GearState.Uninitialized) return true; var c = Of(__instance); return c == null || c.mine;
    }
    static void Wheels(Craft c)
    {
        var a = c.a; if (!a.LocalSim || a.rb == null || a.disabled) return; float h = a.radarAlt; bool up = a.gearState == LandingGear.GearState.LockedRetracted, down = a.gearState == LandingGear.GearState.LockedExtended;
        if ((down && h > 1.2f) || (up && h < .7f)) { c.mine = true; try { a.SetGear(up); } finally { c.mine = false; } }
    }
    // skids do not travel: no second of blinking between up and down
    static bool AtOnce(Aircraft __instance, bool gearDeployed)
    {
        if (!Ours(__instance) || __instance.gearState == LandingGear.GearState.Uninitialized) return true;
        __instance.SetGear(gearDeployed ? LandingGear.GearState.LockedExtended : LandingGear.GearState.LockedRetracted); return false;
    }
    // the game switches wheels off when they are up. Skids stay where they are and must carry her at any time
    static void Contacts(LandingGear __instance)
    {
        if (fLegCraft == null || !(fLegCraft.GetValue(__instance) is Aircraft a) || !Ours(a)) return; if (!a.remoteSim) __instance.enabled = true; if (fFold != null) fFold.SetValue(__instance, 0f);
    }
    static bool NoLamp(GearIndicator __instance)
    {
        if (!(fLampCraft.GetValue(__instance) is Aircraft a) || !Ours(a)) return true;
        foreach (var f in new[] { fLamp, fBrakeLamp, fLampText }) if (f.GetValue(__instance) is Behaviour b && b && b.enabled) b.enabled = false; return false;
    }
    static void NoLine(SystemStatusDisplay __instance)
    {
        if (!(fPanelCraft.GetValue(__instance) is Aircraft a) || !Ours(a)) return; foreach (var f in fPanel) if (f != null && f.GetValue(__instance) is Behaviour b && b) b.enabled = false;
    }
    static void Broke(Craft c, LandingGear g)
    {
        c.legs.Remove(g); if (c.breaking || mBreak == null || g == null || g.name.Length < 7) return; c.breaking = true;
        try { char side = g.name[g.name.Length - 1]; foreach (var q in c.legs.ToArray()) if (q != null && q.name[q.name.Length - 1] == side) mBreak.Invoke(q, null); } catch (Exception e) { Log.LogWarning("skid: " + e.Message); } finally { c.breaking = false; }
        Say(c, g.name + " broke off");
    }
    static void Step(Aircraft __instance)
    {
        var c = Of(__instance); if (c == null) return; if (c.show == null) { c.show = c.a.gameObject.AddComponent<AdderShow>(); c.show.a = c.a; } Wheels(c); if (recorder.Value) Record(c);
    }

    // ---- 4. tail rotor: anticlockwise main rotor anti-torque guard (idempotent with 0.0.20+ prefab), plus blade pitch visual
    static void TailForce(Aircraft ___aircraft, Transform ___thrustVector, RotorShaft ___rotorShaft)
    {
        if (!Ours(___aircraft) || !___rotorShaft || !___thrustVector) return;
        var body = ___aircraft.transform;
        if (Vector3.Dot(___thrustVector.forward, body.right) > .95f)
        {
            ___thrustVector.localRotation *= Quaternion.Euler(0f, 180f, 0f);
            Log.LogInfo("tail thrust vector corrected to " + body.InverseTransformDirection(___thrustVector.forward));
        }
    }
    static void AntiTorque(Aircraft ___aircraft, RotorShaft ___rotorShaft, ref float ___trimThrust)
    {
        if (___rotorShaft && Ours(___aircraft)) ___trimThrust = -Mathf.Abs(___trimThrust);
    }
    internal static float Pitch(DuctedFan f) => fThrust == null || fMaxThrust == null ? 0f : 15f * Mathf.Clamp((float)fThrust.GetValue(f) / Mathf.Max(1f, (float)fMaxThrust.GetValue(f)), -1f, 1f);
    internal static bool Fast(DuctedFan f) => f.GetRPM() * Time.timeScale >= (fRpmLimit == null ? 900f : (float)fRpmLimit.GetValue(f));

    // Stock warning meshes each contain two widely separated lamps. Keep the
    // stock renderers (including their warning logic and materials), replacing
    // only their faces with lenses in the Adder hood boxes from build/cock.py.
    static Mesh missileLenses, terrainLenses;
    static Mesh Lenses(float x)
    {
        var vertices = new List<Vector3>();
        var uv = new List<Vector2>();
        var triangles = new List<int>();
        // Axes in cockpit_R_interior, whose origin matches the aircraft datum.
        // Lens plane is 0.45 mm proud of the bezel and tilted up eight degrees.
        var up = new Vector3(0f, .9902681f, .1391731f) * .0049f;
        var right = Vector3.right * .0087f;
        foreach (float side in new[] { -1f, 1f })
        foreach (var center in new[] { new Vector3(side*x,.297227f,3.562448f),
                                       new Vector3(side*x,.522227f,2.252448f) })
        {
            int k = vertices.Count;
            vertices.AddRange(new[] { center-right-up, center-right+up, center+right+up, center+right-up });
            uv.AddRange(new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right });
            triangles.AddRange(new[] { k,k+1,k+2,k,k+2,k+3 });
        }
        var mesh = new Mesh { name = "Adder warning lenses", vertices = vertices.ToArray(),
                              uv = uv.ToArray(), triangles = triangles.ToArray() };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }
    static void FitWarnings(Aircraft ___aircraft, Renderer[] ___lightRenderers, Renderer ___terrainWarningRenderer)
    {
        if (!Ours(___aircraft) || !GameManager.IsLocalAircraft(___aircraft)) return;
        void Fit(Renderer r, bool terrain)
        {
            if (r == null || r.transform.parent == null || r.transform.parent.name != "cockpit_R_interior") return;
            var filter = r.GetComponent<MeshFilter>();
            if (filter == null) return;
            if (terrain && terrainLenses == null) terrainLenses = Lenses(.115f);
            if (!terrain && missileLenses == null) missileLenses = Lenses(.141f);
            filter.sharedMesh = terrain ? terrainLenses : missileLenses;
            r.transform.localScale = Vector3.one;
            r.transform.localPosition = Vector3.zero;
            r.transform.localRotation = Quaternion.identity;
        }
        foreach (var lamp in ___lightRenderers) Fit(lamp, false);
        Fit(___terrainWarningRenderer, true);
    }

    // ---- 6. screens
    static readonly string[] RingNames = { "range", "range (1)", "range (2)", "range (3)" }, RingOpt = { "20", "15", "10", "5" }, RingRdr = { "40", "30", "20", "10" };
    static void SetScope(TacScreen t, bool hasRadar)
    {
        var cone = fTacCone != null ? fTacCone.GetValue(t) as Image : null;
        var line = fTacLine != null ? fTacLine.GetValue(t) as Image : null;
        if (cone != null) { cone.enabled = false; cone.gameObject.SetActive(hasRadar); }
        if (line != null) { if (!hasRadar) line.enabled = false; line.gameObject.SetActive(hasRadar); }
        if (!hasRadar && fTacOn != null) fTacOn.SetValue(t, false);
        if (fTacSize != null) fTacSize.SetValue(t, hasRadar ? 80000f : 40000f);
        var labels = hasRadar ? RingRdr : RingOpt;
        foreach (var k in t.GetComponentsInChildren<TextMeshProUGUI>(true))
            for (int i = 0; i < RingNames.Length; i++) if (k.name == RingNames[i]) k.text = labels[i];
    }
    static readonly FieldInfo optical = AccessTools.Field(typeof(TacScreen), "opticalScanner"),
        pixels = AccessTools.Field(typeof(TacScreen), "metersPerPixel"),
        layer = AccessTools.Field(typeof(TacScreen), "iconLayer");
    static readonly Dictionary<TacScreen, Scope> scopes = new Dictionary<TacScreen, Scope>();
    sealed class Scope
    {
        readonly TacScreen screen;
        readonly Aircraft craft;
        readonly Action radarScan, opticalScan;
        TargetDetector source;
        bool radarMode;
        public Scope(TacScreen t, Aircraft a)
        {
            screen = t;
            craft = a;
            radarScan = (Action)Delegate.CreateDelegate(typeof(Action), t, AccessTools.Method(typeof(TacScreen), "TacScreen_OnRadarScan"));
            opticalScan = (Action)Delegate.CreateDelegate(typeof(Action), t, AccessTools.Method(typeof(TacScreen), "TacScreen_OnOpticalScan"));
            // Replace only the stock scan callback. Leave timers and other cockpit events intact.
            if (a.radar != null) a.radar.onScan -= radarScan;
            var old = optical.GetValue(t) as TargetDetector;
            if (old != null) old.onScan -= opticalScan;
            Sync(true);
        }
        public void Stop()
        {
            if (!ReferenceEquals(source, null)) source.onScan -= Scan;
            source = null;
        }
        void Scan()
        {
            // A rearm can replace the detector between Update and the scan event.
            if (screen == null || craft == null || source == null) return;
            if (radarMode) { if (craft.radar == source && source.activated) radarScan(); }
            else if (craft.radar == null) opticalScan();
        }
        public void Sync(bool first = false)
        {
            if (craft == null) return;
            var r = craft.radar;
            if (r != null)
            {
                var part = r.GetComponentInParent<UnitPart>();
                if (!r.IsOperational() || (part != null && part.IsDetached()))
                {
                    craft.SetRadar(null);
                    r = craft.radar;
                }
            }
            bool fitted = r != null;
            if (!first && fitted == radarMode && source != null && (!fitted || ReferenceEquals(source, r)))
            {
                if (fitted && (bool)fTacOn.GetValue(screen) != r.activated) ShowSweep(r.activated);
                return;
            }
            Stop();
            if (first || radarMode != fitted)
            {
                SetScope(screen, fitted);
                var rect = ((Transform)layer.GetValue(screen)).GetComponent<RectTransform>();
                pixels.SetValue(screen, rect.rect.height / (float)fTacSize.GetValue(screen));
            }
            radarMode = fitted;
            source = fitted ? r : craft.GetComponentsInChildren<TargetDetector>().FirstOrDefault(d => !(d is Radar));
            optical.SetValue(screen, fitted ? null : source);
            if (source != null) source.onScan += Scan;
            ShowSweep(fitted && r.activated);
        }
        void ShowSweep(bool active)
        {
            fTacOn.SetValue(screen, active);
            ((Image)fTacCone.GetValue(screen)).enabled = active;
            ((Image)fTacLine.GetValue(screen)).enabled = active;
        }
    }
    static void TacInit(TacScreen __instance, Aircraft aircraft)
    {
        if (!Ours(aircraft)) return;
        TacStop(__instance);
        scopes[__instance] = new Scope(__instance, aircraft);
    }
    static void TacTick(TacScreen __instance)
    {
        if (scopes.TryGetValue(__instance, out var state)) state.Sync();
    }
    static void TacStop(TacScreen __instance)
    {
        if (!scopes.TryGetValue(__instance, out var state)) return;
        state.Stop();
        scopes.Remove(__instance);
    }
    static bool IconRadar(Aircraft ___aircraft, Image ___radarFrame, TextMeshProUGUI ___radarText)
    {
        if (!Ours(___aircraft)) return true;
        var r = ___aircraft.radar;
        ___radarText.text = r != null ? "RDR" : "OPT";
        ___radarFrame.color = r != null && r.activated ? NuclearOption.UIStyleSystem.ThemeManager.Active.ColorTheme.AllClear : Color.grey;
        return false;
    }
    static void WatchIcons(SystemIcons __instance, Aircraft aircraft, Image ___radarFrame, TextMeshProUGUI ___radarText)
    {
        if (!Ours(aircraft)) return;
        __instance.gameObject.AddComponent<AdderRadarWatch>().Bind(aircraft, () => IconRadar(aircraft, ___radarFrame, ___radarText));
    }
    static void WatchPage(PylonIndicator __instance)
    {
        var a = fPage.GetValue(__instance) as Aircraft;
        if (Ours(a)) __instance.gameObject.AddComponent<AdderRadarWatch>().Bind(a, () => Page(__instance));
    }
    static readonly string[] Slot = { "NOSE", "L.INNER", "R.INNER", "L.OUTER", "R.OUTER", "L.TIP", "R.TIP" };
    static bool RadarStation(Aircraft a, int i, out string name, out string count)
    {
        name = "EMPTY";
        count = "";
        if (i != 6 || a.radar == null) return false;
        name = "RADAR";
        count = a.radar.activated ? "ON" : "OFF";
        return true;
    }
    static void Station(Aircraft a, int i, out string name, out string count, out Sprite icon)
    {
        icon = null; List<Weapon> w;
        if (RadarStation(a, i, out name, out count)) return;
        if (!a.weaponManager.HardpointsIndexes.TryGetValue(i, out w) || w.All(q => q == null || q.info == null))
        {
            return;
        }
        if (i == 0 && a.weaponManager.hardpointSets.Length > 0 && IsSecond(a.weaponManager.hardpointSets[0].mount))
        {
            var two = w.Where(q => q != null && q.info != null && q.transform.parent != null && q.transform.parent.name == "m28_guns").ToArray();
            if (two.Length > 0) { name = "12.7 / 40MM"; count = string.Join(" / ", two.Select(q => q.ammo.ToString())); icon = two[0].info.weaponIcon; return; }
        }
        w = w.Where(q => q != null && q.info != null).Distinct().ToList(); // the list keeps guns of earlier loads
        var info = w.First(q => q != null && q.info != null).info; int n = w.Where(q => q != null).Sum(q => q.ammo); name = (info.shortName ?? "").Replace("GUN ", "").ToUpperInvariant(); while (name.Length > 9 && name.LastIndexOf(' ') > 0) name = name.Substring(0, name.LastIndexOf(' ')); icon = info.weaponIcon;
        count = info.energy || w.Any(q => q is JammingPod) ? "READY" : n <= 0 ? "EMPTY" : info.gun ? n.ToString() : "x" + n;
    }
    static void Page(PylonIndicator __instance)
    {
        try
        {
            var a = fPage.GetValue(__instance) as Aircraft; if (!Ours(a) || a.weaponManager == null) return;
            for (int i = 0; i < Slot.Length; i++)
            {
                var b = __instance.transform.Find("Box_" + i); if (b == null) return; string name, count; Sprite icon; Station(a, i, out name, out count, out icon);
                b.Find("WPN").GetComponent<TextMeshProUGUI>().text = name; b.Find("Value").GetComponent<TextMeshProUGUI>().text = count; foreach (var n in new[] { "Icon" }) { var t = b.Find(n); if (t == null) continue; var im = t.GetComponent<Image>(); im.sprite = icon; im.enabled = icon != null; } // the page has no icons since 0.0.11
            }
        }
        catch (Exception e) { Log.LogWarning("weapon page: " + e.Message); }
    }
    static void Boot(BootHandler __instance)
    {
        try
        {
            var a = fBoot.GetValue(__instance) as Aircraft; if (!Ours(a) || a.weaponManager == null) return; var t = __instance.transform.root.GetComponentsInChildren<TextMeshProUGUI>(true).FirstOrDefault(q => q.name == "BootStores"); if (t == null) return;
            var s = new StringBuilder("<b>ARMAMENT</b>"); for (int i = 0; i < Slot.Length; i++) { string name, count; Sprite icon; Station(a, i, out name, out count, out icon); if (name.Length > 13) name = name.Substring(0, 13); s.Append('\n').Append(Slot[i].PadRight(9)).Append(name.PadRight(14)).Append(count.PadLeft(5)); }
            t.text = s.ToString();
        }
        catch (Exception e) { Log.LogWarning("start-up list: " + e.Message); }
    }

    // ---- 7. weapons of the Kuznia pack: key and places (I inner, O outer, T both tips)
    public static readonly string[] Guests = { "KZ_AA73_x1 OT", "KZ_AA73R_x1 OT", "KZ_AA9_x4 IO", "KZ_AG29_x1 O", "KZ_HR80_x20 IO", "KZ_HR122_x5 IO" };
    internal static int Hang()
    {
        var look = Encyclopedia.WeaponLookup; if (look == null || Encyclopedia.i == null || Encyclopedia.i.aircraft == null) return 0; AircraftDefinition d = null; foreach (var a in Encyclopedia.i.aircraft) if (a != null && a.jsonKey == Key) d = a;
        var w = d == null || d.unitPrefab == null ? null : d.unitPrefab.GetComponentInChildren<WeaponManager>(true); if (w == null || w.hardpointSets == null || w.hardpointSets.Length < 5) return 0; int n = 0;
        foreach (var g in Guests)
        {
            int q = g.IndexOf(' '); WeaponMount m; if (!look.TryGetValue(g.Substring(0, q), out m) || m == null || Radar(m)) continue;
            foreach (var c in g.Substring(q + 1)) foreach (int k in c == 'I' ? new[] { 1 } : c == 'O' ? new[] { 2 } : new[] { 3, 4 }) { var o = w.hardpointSets[k].weaponOptions; if (!o.Contains(m)) { o.Add(m); n++; } }
        }
        if (n > 0) Log.LogInfo("weapons of the Kuznia pack: " + n + " places"); return n;
    }

    // ---- 8. flight recorder, begun anew with every start of the game
    static string file; static bool failed; static readonly StringBuilder buf = new StringBuilder();
    static string N(float f, string s = "F1") => f.ToString(s, CultureInfo.InvariantCulture);
    static void Write(string l) { if (failed) return; try { if (file == null) { file = Path.Combine(Paths.BepInExRootPath, "adder_flight.csv"); File.WriteAllText(file, ""); } buf.Append(l).Append('\n'); if (buf.Length > 4000 || l[0] == '#') { File.AppendAllText(file, buf.ToString()); buf.Clear(); } } catch (Exception e) { failed = true; Log.LogWarning("no flight recorder: " + e.Message); } }
    static void Say(Craft c, string what) { if (c.a == null || !c.a.LocalSim) return; var l = "# " + N(Time.time) + " " + what + ", " + N(c.a.speed * 3.6f, "F0") + " km/h, " + N(c.a.radarAlt, "F0") + " m"; Log.LogInfo(l); if (recorder.Value) Write(l); }
    static readonly FieldInfo fTorque = AccessTools.Field(typeof(RotorShaft), "torqueFromEngine");
    static void Record(Craft c)
    {
        var a = c.a; if (failed || !a.LocalSim || a.rb == null || a.disabled || c.mast == null) return;
        if (c.tick == 60 || c.tick == 1500)
        {
            float m = 0f; var g = Vector3.zero; foreach (var p in a.partLookup) if (p != null && !p.IsDetached() && p.CenterOfMass != null) { m += p.GetMass(); g += p.GetMass() * a.transform.InverseTransformPoint(p.CenterOfMass.position); }
            if (m > 0f) { g /= m; Say(c, "weight " + N(m, "F0") + " kg, balance " + N(g.x, "F3") + " / " + N(g.y, "F2") + " / " + N(g.z, "F3")); }
        }
        if (++c.tick % 5 != 0) return; if (c.tick == 5) Write("time,kmh,alt,climb,nose,bank,turnx,turny,turnz,pitch,roll,yaw,throttle,rpm,power,tailpitch,skids,x,z");
        var i = a.GetInputs(); if (i == null) return; var t = a.transform; var w = t.InverseTransformDirection(a.rb.angularVelocity) * Mathf.Rad2Deg; var pos = t.GlobalPosition(); float rpm = c.mast.GetRPM();
        var sb = new StringBuilder(N(Time.time, "F2")); foreach (var f in new[] { a.speed * 3.6f, a.radarAlt, a.rb.linearVelocity.y, Mathf.Asin(Mathf.Clamp(t.forward.y, -1f, 1f)) * Mathf.Rad2Deg, Mathf.Atan2(-t.right.y, t.up.y) * Mathf.Rad2Deg, w.x, w.y, w.z }) sb.Append(',').Append(N(f));
        foreach (var f in new[] { i.pitch, i.roll, i.yaw, i.throttle }) sb.Append(',').Append(N(f, "F2")); foreach (var f in new[] { rpm, fTorque == null ? 0f : (float)fTorque.GetValue(c.mast) * rpm / 9549.3f, c.show == null ? 0f : c.show.pitch, (float)(int)a.gearState, pos.x, pos.z }) sb.Append(',').Append(N(f)); Write(sb.ToString());
    }
}

// what can be seen: tail blades, blinking lights
public class AdderShow : MonoBehaviour
{
    public Aircraft a; public float pitch;
    DuctedFan fan; readonly Transform[] blade = new Transform[4]; readonly Quaternion[] rest = new Quaternion[4]; Transform slider; Vector3 slider0; readonly List<Renderer> single = new List<Renderer>(); bool hidden;
    readonly List<Behaviour> lamps = new List<Behaviour>(); readonly List<Renderer> glows = new List<Renderer>(); bool lit = true;

    void Start()
    {
        AdderRules.Log.LogInfo("Clean pylon meshes: "+AdderMounts.AdderRails.CleanWings(AdderRules.Parts<MeshFilter>(a)));
        foreach (var t in AdderRules.Parts<Transform>(a))
        {
            if (t.name.StartsWith("tailBlade_") && t.name.Length == 11) { int i = t.name[10] - '1'; if (i >= 0 && i < 4) { blade[i] = t; rest[i] = t.localRotation; single.AddRange(t.GetComponentsInChildren<Renderer>(true)); } }
            else if (t.name == "tailSlider") { slider = t; slider0 = t.localPosition; }
            else if (t.name == "beacon_top" || t.name == "beacon_belly") { foreach (var l in t.GetComponentsInChildren<Light>(true)) lamps.Add(l); glows.AddRange(t.GetComponentsInChildren<Renderer>(true)); }
        }
        fan = AdderRules.Parts<DuctedFan>(a).FirstOrDefault(); AdderRules.Log.LogInfo("Adder: tail blades " + blade.Count(b => b != null) + ", slider " + (slider != null) + ", lights " + lamps.Count);
    }
    // the four blades on their own axes; z of the head points to the helicopter's left
    public static void Turn(Transform[] blade, Quaternion[] rest, Transform slider, Vector3 slider0, float p)
    {
        for (int i = 0; i < 4; i++) if (blade[i] != null) blade[i].localRotation = rest[i] * Quaternion.Euler(0f, p, 0f);
        if (slider != null) slider.localPosition = slider0 + Vector3.forward * (SliderWay * Mathf.Sin(p * Mathf.Deg2Rad));
    }
    public const float SliderWay = .097f;
    void LateUpdate()
    {
        if (a == null) return; float dt = Time.deltaTime;
        if (fan != null)
        {
            bool fast = AdderRules.Fast(fan); if (fast != hidden) { hidden = fast; foreach (var r in single) if (r != null) r.forceRenderingOff = fast; }
            float want = a.disabled ? pitch : AdderRules.Pitch(fan); if (!fast || Mathf.Abs(want - pitch) > .3f) { pitch = Mathf.MoveTowards(pitch, want, 60f * dt); Turn(blade, rest, slider, slider0, pitch); }
        }
        bool on = Mathf.Repeat(Time.time, 1.1f) < .16f; if (on != lit) { lit = on; foreach (var l in lamps) if (l != null) l.enabled = on; foreach (var r in glows) if (r != null) r.forceRenderingOff = !on; }
    }
}

// The stock icons cache radar availability at spawn. Keep their original event
// subscription bookkeeping intact and refresh both displays on physical changes.
public sealed class AdderRadarWatch : MonoBehaviour
{
    Aircraft craft;
    Action refresh;
    TargetDetector previous;
    bool active;
    public void Bind(Aircraft a, Action update) { craft = a; refresh = update; }
    void LateUpdate()
    {
        if (craft == null) return;
        TargetDetector current = craft.radar != null ? craft.radar : null;
        bool on = current != null && current.activated;
        if (ReferenceEquals(previous, current) && active == on) return;
        previous = current;
        active = on;
        refresh();
    }
}
