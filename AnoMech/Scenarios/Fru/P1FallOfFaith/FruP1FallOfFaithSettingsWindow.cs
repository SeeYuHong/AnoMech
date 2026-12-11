using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Fru.P1FallOfFaith;

public sealed class FruP1FallOfFaithSettingsWindow
{
    private static readonly string[] Tethers = ["1st", "2nd", "3rd", "4th", "None"];

    public FruP1FallOfFaithStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (ImGui.Button("Auto")) ResetAll();
        if (SettingsGrid.Begin("##frup1fallofaith"))
        {
            DrawPlayerTether();
            for (var i = 0; i < FruP1FallOfFaithState.TetherCount; i++) DrawElement(i);
            SettingsGrid.End();
        }
    }

    private void ResetAll()
    {
        Overrides.PlayerTether = null;
        for (var i = 0; i < FruP1FallOfFaithState.TetherCount; i++) Overrides.Lightning[i] = null;
    }

    private void DrawPlayerTether()
    {
        SettingsGrid.Row("Your tether:");
        if (ImGui.RadioButton("Auto##foftether", Overrides.PlayerTether == null)) Overrides.PlayerTether = null;
        for (var i = 0; i < Tethers.Length; i++)
        {
            ImGui.SameLine();
            if (ImGui.RadioButton($"{Tethers[i]}##foftether", Overrides.PlayerTether == i)) Overrides.PlayerTether = i;
        }
    }

    private void DrawElement(int tether)
    {
        var v = Overrides.Lightning[tether];
        SettingsGrid.Row($"{Tethers[tether]} tether:");
        if (ImGui.RadioButton($"Auto##fofel{tether}", v == null)) Overrides.Lightning[tether] = null;
        ImGui.SameLine();
        if (ImGui.RadioButton($"Fire##fofel{tether}", v == false)) Overrides.Lightning[tether] = false;
        ImGui.SameLine();
        if (ImGui.RadioButton($"Lightning##fofel{tether}", v == true)) Overrides.Lightning[tether] = true;
    }
}
