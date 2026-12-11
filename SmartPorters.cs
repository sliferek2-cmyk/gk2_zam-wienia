using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Reflection.Emit;
using System.Security.Cryptography;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;

namespace GK2.SmartPorters
{
    [BepInPlugin(Guid, "GK2 Smart Porters", "0.2.0")]
    public sealed partial class Plugin : BaseUnityPlugin
    {
        public const string Guid = "pl.smartporters.gk2";
        private const string ExpectedSha = "7f8170ceee77ca3750aae1532a989f696742ecccb16491090dffb3f52099dfa4";
        private const string FactoryStation = "porter_station_conveyor_storage";
        private static Plugin self;
        private static ConfigEntry<bool> enabled;
        private static ConfigEntry<bool> diagnostics;
        private static Harmony harmony;
        private static MethodInfo take, fill, add, countInventory, countPalettes, currentOrders, zoneById, getZombie;
        private static Type mainGame, zombieType, needType, inventoryType, itemType, vendorSystemType, worldType, zombieSystemType;
        private static readonly Dictionary<string, MemberInfo> members = new Dictionary<string, MemberInfo>();
        private static readonly Dictionary<string, string> lastDecision = new Dictionary<string, string>();
        private static DateTime nextError = DateTime.MinValue;
        private const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

        private void Awake()
        {
            self = this;
            enabled = Config.Bind("Ogolne", "Wlaczony", true, "Ogranicza wysylke paczek z fabryki do aktywnych zamowien. Po wylaczeniu: oryginalne zachowanie.");
            diagnostics = Config.Bind("Ogolne", "Diagnostyka", false, "Zapisuje zmiany decyzji o wysylce w logu BepInEx.");
            stockEnabled = Config.Bind("SmartStock", "Wlaczony", true, "Uzupelnianie drewna do rzeczywistej wolnej pojemnosci magazynu docelowego.");
            try
            {
                Assembly game = null;
                foreach (Assembly a in AppDomain.CurrentDomain.GetAssemblies())
                    if (a.GetName().Name == "Assembly-CSharp") { game = a; break; }
                if (game == null) throw new InvalidOperationException("Nie znaleziono Assembly-CSharp.");
                string sha;
                using (SHA256 h = SHA256.Create())
                using (FileStream f = File.OpenRead(game.Location))
                    sha = BitConverter.ToString(h.ComputeHash(f)).Replace("-", "").ToLowerInvariant();
                if (sha != ExpectedSha)
                {
                    Logger.LogWarning("Smart Porters NIEAKTYWNY: inny plik Assembly-CSharp.dll. SHA256: " + sha);
                    return;
                }
                mainGame = RequireType(game, "MainGame");
                zombieType = RequireType(game, "ZombieWgoData");
                needType = RequireType(game, "NeedItemData");
                inventoryType = RequireType(game, "Inventory");
                itemType = RequireType(game, "Item");
                vendorSystemType = RequireType(game, "VendorSystem");
                worldType = RequireType(game, "WorldData");
                zombieSystemType = RequireType(game, "ZombieSystemData");
                Type zoneType = RequireType(game, "WorldZoneData");
                Type orderType = RequireType(game, "VendorOrderData");
                Type orderDefType = RequireType(game, "VendorOrderDef");
                Type wgoType = RequireType(game, "WgoData");
                Type saveType = RequireType(game, "GameSave");
                take = RequireMethod(zombieType, "PorterTryTakeItemFromInventory", typeof(void), inventoryType, needType);
                fill = RequireMethod(zombieType, "PorterTryFillEmptySlotsFromInventory", typeof(void), inventoryType, needType, typeof(int));
                add = RequireMethod(zombieType, "PorterAddTakenItems", typeof(void), inventoryType, typeof(string), typeof(int));
                countInventory = RequireMethod(itemType, "GetTotalCountInInventory", typeof(int), typeof(string), itemType, typeof(bool));
                countPalettes = RequireMethod(zoneType, "CountItemsOnTownPalettes", typeof(int), typeof(string));
                currentOrders = RequireMethod(vendorSystemType, "GetCurrentOrders", null);
                zoneById = RequireMethod(worldType, "GetWorldZoneDataById", zoneType, typeof(string));
                getZombie = RequireMethod(zombieSystemType, "GetZombie", zombieType, RequireType(game, "SGuid"));
                // Validate all essential member names before patching anything.
                RequireMember(mainGame, "Instance"); RequireMember(mainGame, "WorldData"); RequireMember(mainGame, "ZombieSystemData"); RequireMember(mainGame, "GameSave");
                RequireMember(saveType, "vendorSystem"); RequireMember(zombieType, "AttachedWgoData"); RequireMember(zombieType, "porterInventory");
                RequireMember(wgoType, "id"); RequireMember(inventoryType, "Data"); RequireMember(needType, "id");
                RequireMember(orderType, "State"); RequireMember(orderType, "Count"); RequireMember(orderType, "Definition");
                RequireMember(orderDefType, "itemId"); RequireMember(orderDefType, "count"); RequireMember(orderDefType, "isUrgent");
                RequireMember(zombieSystemType, "zombieOnSceneWgoIds");
                Type tupleType = currentOrders.ReturnType.GetGenericArguments()[0];
                RequireMember(tupleType, "Item1");
                InitializeStock(game, zoneType, wgoType);
                harmony = new Harmony(Guid);
                MethodInfo transpiler = typeof(Plugin).GetMethod("LimitStockTranspiler", All);
                harmony.Patch(take, transpiler: new HarmonyMethod(transpiler));
                harmony.Patch(fill, transpiler: new HarmonyMethod(transpiler));
                harmony.Patch(add, prefix: new HarmonyMethod(typeof(Plugin).GetMethod("LimitTransferPrefix", All)));
                Logger.LogInfo("Smart Porters 0.2.0: aktywny; zgodny SHA256; 3 poprawki Harmony. Smart Stock: " + (stockReady ? "gotowy" : "niedostepny") + ".");
            }
            catch (Exception ex)
            {
                RemovePatches();
                Logger.LogError("Smart Porters NIEAKTYWNY: " + ex);
            }
        }

        private void OnDestroy() { RemovePatches(); }

        private static void RemovePatches()
        {
            if (harmony == null) return;
            foreach (MethodInfo m in new MethodInfo[] { take, fill, add })
            {
                if (m == null) continue;
                try { harmony.Unpatch(m, HarmonyPatchType.All, Guid); }
                catch (Exception ex) { if (self != null) self.Logger.LogError("Unpatch: " + ex); }
            }
            harmony = null;
        }

        private static Type RequireType(Assembly a, string name)
        {
            Type t = a.GetType(name, false);
            if (t == null) throw new MissingMemberException(name);
            return t;
        }
        private static MethodInfo RequireMethod(Type t, string name, Type result, params Type[] args)
        {
            MethodInfo m = t.GetMethod(name, All, null, args, null);
            if (m == null || (result != null && m.ReturnType != result)) throw new MissingMethodException(t.FullName, name);
            return m;
        }
        private static MemberInfo RequireMember(Type t, string name)
        {
            string key = t.AssemblyQualifiedName + "|" + name;
            MemberInfo m;
            if (members.TryGetValue(key, out m)) return m;
            for (Type x = t; x != null; x = x.BaseType)
            {
                FieldInfo f = x.GetField(name, All | BindingFlags.DeclaredOnly);
                if (f != null) { members[key] = f; return f; }
                PropertyInfo p = x.GetProperty(name, All | BindingFlags.DeclaredOnly);
                if (p != null && p.GetIndexParameters().Length == 0) { members[key] = p; return p; }
            }
            throw new MissingMemberException(t.FullName, name);
        }
        private static object Read(Type t, object obj, string name)
        {
            MemberInfo m = RequireMember(t, name);
            FieldInfo f = m as FieldInfo;
            return f != null ? f.GetValue(obj) : ((PropertyInfo)m).GetValue(obj, null);
        }
        private static object Read(object obj, string name)
        {
            if (obj == null) throw new InvalidOperationException("Brak obiektu: " + name);
            return Read(obj.GetType(), obj, name);
        }
        private static int Int(object obj) { return Convert.ToInt32(obj); }
        private static bool IsFactoryPorter(object z)
        {
            if (z == null) return false;
            object station = Read(z, "AttachedWgoData");
            return station != null && String.Equals(Read(station, "id") as string, FactoryStation, StringComparison.Ordinal);
        }

        // The large-item path bypasses PorterAddTakenItems. Both native stock reads
        // must be capped before the game's original loop consumes any item.
        public static IEnumerable<CodeInstruction> LimitStockTranspiler(IEnumerable<CodeInstruction> instructions, MethodBase __originalMethod)
        {
            List<CodeInstruction> output = new List<CodeInstruction>();
            MethodInfo cap = typeof(Plugin).GetMethod("CapStock", All);
            int found = 0;
            foreach (CodeInstruction instruction in instructions)
            {
                output.Add(instruction);
                if ((instruction.opcode == OpCodes.Call || instruction.opcode == OpCodes.Callvirt) && Object.Equals(instruction.operand, countInventory))
                {
                    // Original int on stack; then this, then NeedItemData.
                    output.Add(new CodeInstruction(OpCodes.Ldarg_0));
                    output.Add(new CodeInstruction(OpCodes.Ldarg_2));
                    output.Add(new CodeInstruction(OpCodes.Call, cap));
                    found++;
                }
            }
            int expected = __originalMethod.Name == "PorterTryTakeItemFromInventory" ? 2 : 1;
            if (found != expected) throw new InvalidOperationException("Niezgodny IL: " + __originalMethod.Name + ": " + found + "/" + expected);
            return output;
        }

        public static int CapStock(int stock, object zombie, object need)
        {
            if (stock <= 0 || !AnyLimitEnabled()) return stock;
            string id;
            try { id = Read(need, "id") as string; }
            catch (Exception ex) { Report(ex); return 0; }
            return Limit(stock, zombie, id);
        }
        // Defensive clamp at the common regular-item transfer point.
        // Harmony positional argument __2 is the requested number of items.
        public static void LimitTransferPrefix(object __instance, string __1, ref int __2)
        {
            if (__2 > 0 && AnyLimitEnabled()) __2 = Limit(__2, __instance, __1);
        }
        private static int Limit(int original, object zombie, string id)
        {
            bool scoped;
            try { scoped = IsFactoryPorter(zombie); }
            catch (Exception ex) { Report(ex); return original; } // do not affect unrelated routes
            if (!scoped) return LimitWoodStock(original, zombie, id);
            if (enabled == null || !enabled.Value) return original;
            try
            {
                if (String.IsNullOrEmpty(id)) return 0;
                object instance = Read(mainGame, null, "Instance");
                if (instance == null) return 0;
                object save = Read(instance, "GameSave");
                if (save == null) return 0;
                object system = Read(save, "vendorSystem");
                if (system == null) return 0;
                long demand = 0;
                IEnumerable orders = currentOrders.Invoke(system, null) as IEnumerable;
                if (orders == null) throw new InvalidOperationException("Brak listy zamowien.");
                foreach (object tuple in orders)
                {
                    object order = Read(tuple, "Item1");
                    if (order == null || Int(Read(order, "State")) != 0) continue;
                    object def = Read(order, "Definition");
                    if (def == null) throw new InvalidOperationException("Brak definicji zamowienia.");
                    if (!String.Equals(Read(def, "itemId") as string, id, StringComparison.Ordinal)) continue;
                    int required = Int(Read(def, "count"));
                    int progress = (bool)Read(def, "isUrgent") ? 0 : Int(Read(order, "Count"));
                    demand += Math.Max(0L, (long)required - Math.Max(0, progress));
                }
                if (demand <= 0) return Decision(id, original, 0, 0, 0, 0);
                object world = Read(mainGame, null, "WorldData");
                if (world == null) return 0;
                // The vanilla order resolver counts both these exact zones.
                long port = CountZone(world, "warehouse", id) + CountZone(world, "warehouse_cellar", id);
                long transit = CountInTransit(id);
                int send = (int)Math.Min((long)original, Math.Max(0L, demand - port - transit));
                return Decision(id, original, demand, port, transit, send);
            }
            catch (Exception ex)
            {
                Report(ex);
                return 0; // fail closed: keep the goods at the factory
            }
        }
        private static long CountZone(object world, string zone, string id)
        {
            object z = zoneById.Invoke(world, new object[] { zone });
            if (z == null) throw new InvalidOperationException("Brak strefy: " + zone);
            return Math.Max(0, Int(countPalettes.Invoke(z, new object[] { id })));
        }
        private static long CountInTransit(string id)
        {
            object zs = Read(mainGame, null, "ZombieSystemData");
            if (zs == null) throw new InvalidOperationException("Brak danych zombie.");
            IEnumerable sceneIds = Read(zs, "zombieOnSceneWgoIds") as IEnumerable;
            if (sceneIds == null) throw new InvalidOperationException("Brak listy zombie.");
            long transit = 0;
            foreach (object guid in sceneIds)
            {
                object z = getZombie.Invoke(zs, new object[] { guid });
                if (!IsFactoryPorter(z)) continue;
                object inv = Read(z, "porterInventory");
                if (inv == null) continue;
                object data = Read(inv, "Data");
                if (data == null) throw new InvalidOperationException("Brak ekwipunku tragarza.");
                transit += Math.Max(0, Int(countInventory.Invoke(data, new object[] { id, null, false })));
            }
            return transit;
        }
        private static int Decision(string id, int available, long demand, long port, long transit, int send)
        {
            if (diagnostics != null && diagnostics.Value)
            {
                string msg = "towar=" + id + " zapotrzebowanie=" + demand + " port=" + port + " w_drodze=" + transit + " dostepne=" + available + " wyslij=" + send;
                string prev;
                if (!lastDecision.TryGetValue(id, out prev) || prev != msg)
                {
                    lastDecision[id] = msg;
                    self.Logger.LogInfo(msg);
                }
            }
            return send;
        }
        private static void Report(Exception ex)
        {
            DateTime now = DateTime.UtcNow;
            if (now < nextError) return;
            nextError = now.AddSeconds(15);
            if (self != null) self.Logger.LogWarning("Smart Porters: blad odczytu; sprawdz log. " + ex);
        }
    }
}
