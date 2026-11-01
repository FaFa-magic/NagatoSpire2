using System.Text.Json.Nodes;
using MegaCrit.Sts2.Core.Models;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Models.Capabilities;

namespace NagatoSpire2.NagatoSpire2Code.Capabilities;

[RegisterModelCapability]
public sealed class LoadingCardCapability : CardCapability
{
	public int Sequence { get; private set; }
	public int EnergyValue { get; private set; }

	internal void Set(int sequence, int energyValue)
	{
		AssertMutable();
		Sequence = sequence;
		EnergyValue = energyValue;
		MarkDirty();
	}

	internal void Clear()
	{
		if (Sequence != 0 || EnergyValue != 0)
			Set(0, 0);
	}

	protected override JsonNode? SaveAdditionalState() => Sequence > 0
		? new JsonObject { ["sequence"] = Sequence, ["energy"] = EnergyValue } : null;

	protected override void LoadAdditionalState(JsonNode? state, int schemaVersion)
	{
		Sequence = state?["sequence"]?.GetValue<int>() ?? 0;
		EnergyValue = state?["energy"]?.GetValue<int>() ?? 0;
	}

	public override IModelCapability CloneFor(AbstractModel clonedOwner)
	{
		var clone = (LoadingCardCapability)base.CloneFor(clonedOwner);
		clone.Sequence = 0;
		clone.EnergyValue = 0;
		return clone;
	}
}
