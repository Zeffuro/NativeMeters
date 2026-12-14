using System;
using System.Collections.Generic;
using System.Linq;
using NativeMeters.Data.Stats;
using NativeMeters.Models;

namespace NativeMeters.Services;

public abstract class MeterServiceBase : IMeterService
{
    private readonly Dictionary<Func<Combatant, double>, double> statMaxima = new();
    private CombatDataMessage? maximaData;
    private DateTime maximaFrame;
    private bool maximaPrivacy;

    protected CombatDataMessage? CombatData { get; set; }
    protected CombatDataMessage? LastEvent { get; set; }

    protected List<CombatDataMessage> EncounterHistory { get; } = new();
    protected int SelectedEncounterIndex { get; set; } = -1;
    protected int MaxHistorySize => System.Config?.General?.MaxEncounterHistory ?? 10;
    public virtual event Action? CombatDataUpdated;

    public abstract void ClearMeter();
    public abstract void EndEncounter();
    public abstract void Reconnect();

    public virtual void ResetLocalData()
    {
        CombatData = null;
        LastEvent = null;
        EncounterHistory.Clear();
        SelectedEncounterIndex = -1;
        InvokeCombatDataUpdated();
    }

    protected void InvokeCombatDataUpdated()
    {
        statMaxima.Clear();
        maximaData = null;
        CombatDataUpdated?.Invoke();
    }

    private static void AssignPrivacyIndices(IEnumerable<Combatant> combatants)
    {
        var list = combatants.ToList();
        int index = 1;
        foreach (var combatant in list)
        {
            combatant.PrivacyIndex = index++;
        }
    }

    protected void ArchiveCurrentEncounter()
    {
        if (CombatData == null) return;

        if (EncounterHistory.Count > 0 && CombatData.IsSameEncounter(EncounterHistory.FirstOrDefault()))
            return;

        EncounterHistory.Insert(0, CombatData);
        if (IsViewingHistory)
        {
            SelectedEncounterIndex++;
            if (SelectedEncounterIndex >= MaxHistorySize) SelectedEncounterIndex = -1;
        }

        while (EncounterHistory.Count > MaxHistorySize)
        {
            EncounterHistory.RemoveAt(EncounterHistory.Count - 1);
        }
    }

    protected void HandleNewCombatData(CombatDataMessage? newData)
    {
        if (newData?.Encounter == null || newData.Combatant == null || newData.Combatant.Count == 0)
            return;

        if (newData.IsSameEncounter(LastEvent))
            return;

        if (System.Config.General.EnableEncounterHistory &&
            !newData.IsEncounterActive() &&
            !newData.IsSameEncounter(EncounterHistory.FirstOrDefault()))
        {
            ArchiveCurrentEncounter();
        }

        if (System.Config.General.AutoSwitchToLiveEncounter &&
            IsViewingHistory &&
            newData.IsEncounterActive() &&
            IsNewEncounter(newData))
        {
            SelectLiveEncounter();
        }

        LastEvent = CombatData;
        CombatData = newData;
    }

    private bool IsNewEncounter(CombatDataMessage newData)
    {
        if (CombatData?.Encounter?.Title != newData.Encounter?.Title)
            return true;

        if (CombatData?.Encounter?.Duration > newData.Encounter?.Duration)
            return true;

        return false;
    }

    public virtual CombatDataMessage? GetViewedCombatData()
    {
        if (SelectedEncounterIndex < 0 || SelectedEncounterIndex >= EncounterHistory.Count)
            return CombatData;
        return EncounterHistory[SelectedEncounterIndex];
    }

    internal CombatDataMessage? GetBreakdownSnapshot(CombatDataMessage? selection)
    {
        var snapshot = selection ?? CombatData;
        if (snapshot?.Combatant != null && System.Config.General.PrivacyMode)
            AssignPrivacyIndices(snapshot.Combatant.Values);
        return snapshot;
    }

    public virtual IEnumerable<Combatant> GetCombatants()
    {
        var combatants = GetViewedCombatData()?.Combatant?.Values ?? Enumerable.Empty<Combatant>();

        if (System.Config.General.PrivacyMode)
            AssignPrivacyIndices(combatants);

        return combatants;
    }

    public virtual Combatant? GetCombatant(string name)
        => GetViewedCombatData()?.Combatant?.GetValueOrDefault(name);

    public virtual Encounter? GetEncounter()
        => GetViewedCombatData()?.Encounter;

    public void SelectEncounter(int index)
    {
        SelectedEncounterIndex = index;
        InvokeCombatDataUpdated();
    }

    public void ClearHistory()
    {
        EncounterHistory.Clear();
        SelectLiveEncounter();
    }

    internal int IndexOfEncounter(CombatDataMessage? entry)
        => entry == null ? -1 : EncounterHistory.IndexOf(entry);

    public void SelectLiveEncounter() => SelectEncounter(-1);

    public IReadOnlyList<CombatDataMessage> GetEncounterHistory() => EncounterHistory;

    public bool IsViewingHistory => SelectedEncounterIndex >= 0;
    public int SelectedHistoryIndex => SelectedEncounterIndex;

    public double GetMaxCombatantStat(Func<Combatant, double> selector)
    {
        if (!StatSelector.IsBuiltIn(selector))
            return GetCombatants().Any() ? GetCombatants().Max(selector) : 1.0;

        var data = GetViewedCombatData();
        var frame = Service.Framework.LastUpdateUTC;
        var privacy = System.Config.General.PrivacyMode;
        if (!ReferenceEquals(maximaData, data) || maximaFrame != frame || maximaPrivacy != privacy)
        {
            statMaxima.Clear();
            maximaData = data;
            maximaFrame = frame;
            maximaPrivacy = privacy;
        }

        if (statMaxima.TryGetValue(selector, out var maximum))
        {
            if (privacy) _ = GetCombatants();
            return maximum;
        }

        maximum = GetCombatants().Any() ? GetCombatants().Max(selector) : 1.0;
        statMaxima[selector] = maximum;
        return maximum;
    }

    public virtual bool HasCombatData()
        => GetViewedCombatData() != null;

    public virtual bool IsConnected => false;
}
