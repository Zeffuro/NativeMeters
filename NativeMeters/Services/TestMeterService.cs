using System;
using System.Collections.Generic;
using System.Linq;
using NativeMeters.Models;

namespace NativeMeters.Services;

public class TestMeterService : MeterServiceBase, IDisposable
{
    private bool disposed;
    private readonly List<Combatant> fixedCombatants;
    private DateTime lastUpdate = DateTime.MinValue;

    public TestMeterService()
    {
        fixedCombatants = FakeCombatantFactory.CreateFixedCombatants(40);
    }

    internal TestMeterService(TestMeterService source)
    {
        fixedCombatants = source.fixedCombatants;
        CombatData = source.GetViewedCombatData();
        lastUpdate = source.lastUpdate;
    }

    internal bool IsMoving { get; set; }

    public void Tick()
    {
        if (disposed || (!IsMoving && CombatData != null)) return;
        if ((DateTime.Now - lastUpdate).TotalSeconds < 1) return;

        GenerateFakeData();
    }

    internal Combatant? GetSampleCombatant() => GetCombatant(fixedCombatants[0].Name);

    private void GenerateFakeData()
    {
        lastUpdate = DateTime.Now;
        var combatants = fixedCombatants
            .Select((combatant, i) =>
            {
                var newCombatant = FakeCombatantFactory.CreateFakeCombatant(combatant.Name, i + 1);
                newCombatant.Job = combatant.Job;
                return newCombatant;
            })
            .ToDictionary(c => c.Name, c => c);

        CombatData = new CombatDataMessage
        {
            Type = "test",
            Encounter = FakeEncounterFactory.CreateFakeEncounter(combatants.Values),
            Combatant = combatants,
            IsActive = "true"
        };

        InvokeCombatDataUpdated();
    }

    public override void ClearMeter()
    {
        CombatData = null;
        InvokeCombatDataUpdated();
    }

    public override void EndEncounter()
    {
        if (CombatData != null)
        {
            CombatData.IsActive = "false";
            ArchiveCurrentEncounter();
        }
    }

    public override void Reconnect()
    {
        GenerateFakeData();
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        CombatData = null;
    }
    public override bool IsConnected => true;
}
