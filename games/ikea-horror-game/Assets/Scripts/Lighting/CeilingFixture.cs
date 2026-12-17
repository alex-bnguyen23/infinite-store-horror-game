using System.Collections.Generic;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace InfiniteStore
{
    // A main ceiling fixture (not an emergency light). While its bank is on it glows and works like an
    // emergency light (its real light joins LightBudget's nearest few); when StoreLights switches that
    // bank off (game rules, Lights out) it goes dark and silent.
    [DisallowMultipleComponent]
    [AutoStaticsCleanup]
    public sealed partial class CeilingFixture : MonoBehaviour
    {
        public static readonly List<CeilingFixture> All = new List<CeilingFixture>();

        [SerializeField] MeshRenderer meshRenderer;
        [SerializeField] int glassSlot;
        [Tooltip("The prefab is built lit; this replaces its glass once the bank is off.")]
        [SerializeField] Material darkGlass;
        [SerializeField] EmergencyLight power;

        Material[] darkMaterials;
        Material[] litMaterials;
        bool isLit;

        // [0, 1): which bank this fixture belongs to, picked from the run's seed by StoreGenerator.
        public float BankRoll { get; private set; }

        void Awake()
        {
            litMaterials = meshRenderer.sharedMaterials;
            darkMaterials = (Material[])litMaterials.Clone();
            if (glassSlot >= 0 && glassSlot < darkMaterials.Length) darkMaterials[glassSlot] = darkGlass;
        }

        void OnEnable() => All.Add(this);

        void OnDisable() => All.Remove(this);

        public void Configure(float bankRoll)
        {
            BankRoll = bankRoll;
            if (power != null) power.Configure(false, bankRoll * 100f); // main lights never flicker
            isLit = !StoreLights.IsLit(bankRoll); // force the first Refresh to apply
            Refresh();
        }

        public void Refresh()
        {
            bool lit = StoreLights.IsLit(BankRoll);
            if (lit == isLit) return;
            isLit = lit;
            meshRenderer.sharedMaterials = lit ? litMaterials : darkMaterials;
            if (power != null) power.enabled = lit;
        }
    }
}
