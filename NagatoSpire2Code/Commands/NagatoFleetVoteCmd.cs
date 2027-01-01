using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Runs;
using NagatoSpire2.NagatoSpire2Code.Cards;
using NagatoSpire2.NagatoSpire2Code.Cards.Token;
using NagatoSpire2.NagatoSpire2Code.Networking;
using NagatoSpire2.NagatoSpire2Code.Nodes.Screens;
using NagatoSpire2.NagatoSpire2Code.Powers;

namespace NagatoSpire2.NagatoSpire2Code.Commands;

public static class NagatoFleetVoteCmd
{
	internal static Task ResolveForPlayer(PlayerChoiceContext context, CardModel source, Player player,
		Func<PlayerChoiceContext, Task> resolve)
	{
		if (context.OwnerId == null || context.OwnerId == player.NetId || LocalContext.NetId is not { } localId)
			return resolve(context);

#if STS2_111
		var branch = new BranchingPlayerChoiceContext(source, localId, GameActionType.Combat, context);
#else
		var branch = new BranchingPlayerChoiceContext(source, localId, context);
#endif
		return branch.AssignTaskAndWaitForPauseOrCompletion(resolve(branch));
	}

	public static async Task Choose(PlayerChoiceContext choiceContext, CardModel source, IReadOnlyList<NagatoFleetChoiceOption> options)
	{
		var combat = source.CombatState;
		var players = GetPlayers(source);
		int winner = await Vote(choiceContext, source, players, options);
		if (winner < 0)
			return;
		foreach (var player in players)
			if (player.Creature.CombatState == combat)
				await ResolveForPlayer(choiceContext, source, player, context =>
					NagatoChoiceCmd.Resolve(context, player, () => options[winner].ApplyTo(context, player, source)));
	}

	public static async Task ElectFlagship(PlayerChoiceContext choiceContext, CardModel source)
	{
		var players = GetPlayers(source);
		if (source.CombatState is not { } combat)
			return;
		var options = players.Select(player =>
		{
			var option = combat.CreateCard<FlagshipNominee>(source.Owner);
			option.PlayerNetId = player.NetId;
			return option;
		}).ToArray();
		int winner = await Vote(choiceContext, source, players, options, election: true);
		if (winner < 0)
			return;
		foreach (var voter in players)
			await ResolveForPlayer(choiceContext, source, voter, context =>
				NagatoChoiceCmd.Resolve(context, voter, async () =>
				{
					if (voter == players[winner] && voter.Creature.CombatState == combat)
						await PowerCmd.Apply<FlagshipPower>(context, voter.Creature, 1m, source.Owner.Creature, source);
				}));
	}

	private static Player[] GetPlayers(CardModel source) => source.Owner.RunState.Players
		.Where(player => player.PlayerCombatState != null && !player.Creature.IsDead &&
			player.Creature.CombatState == source.CombatState).ToArray();

	private static async Task<int> Vote(PlayerChoiceContext choiceContext, CardModel source, Player[] players,
		IReadOnlyList<CardModel> options, bool election = false)
	{
		var combatState = source.CombatState;
		if (players.Length == 0 || options.Count == 0 || CombatManager.Instance.IsOverOrEnding)
			return -1;
		int[] votes;
		int winner;
		var selectors = players.Select(NagatoCardSelectors.For).ToArray();
		if (selectors.All(selector => selector != null))
		{
			votes = new int[players.Length];
			for (int i = 0; i < players.Length; i++)
			{
				var selected = (await selectors[i]!.GetSelectedCards(options, 1, 1)).Single();
				votes[i] = options.ToList().IndexOf(selected);
			}
			winner = SelectWinner(GetWinningOptions(votes, options.Count), source);
		}
		else
		{
			var synchronizer = RunManager.Instance.PlayerChoiceSynchronizer;
			uint id = synchronizer.ReserveChoiceId(source.Owner);
			bool replay = RunManager.Instance.NetService.Type == NetGameType.Replay;
			var lobby = NagatoHostChoiceSync.IsAuthority ? RunManager.Instance.RunLobby : null;
			var ballot = replay ? null : NagatoFleetVoteSync.Begin(source.Owner.NetId, id,
				players.Select(player => player.NetId).ToArray(), options.Count);
			NNagatoFleetVoteScreen? screen = null;
			bool begun = false;
			void RefreshVotes() => screen?.RefreshVotes();
			if (ballot != null)
				ballot.Changed += RefreshVotes;
			try
			{
				if (lobby != null && ballot != null)
				{
					lobby.RemotePlayerDisconnected += ballot.SkipDisconnected;
					foreach (var voter in players.Where(player => !lobby.PlayerIds.Contains(player.NetId)))
						ballot.SkipDisconnected(voter.NetId);
				}
				await NagatoHostChoiceSync.Begin(choiceContext, source.Owner);
				begun = true;
				var local = players.FirstOrDefault(LocalContext.IsMe);
				var failed = new TaskCompletionSource<int[]>();
				uint revision = 0;
				void SubmitVote(int index)
				{
					if (local == null || ballot == null || ballot.IsLocked ||
						ballot.Votes.TryGetValue(local.NetId, out int previous) && previous == index)
						return;
					try
					{
						if (!NagatoFleetVoteSync.Send(source.Owner.NetId, id, local.NetId, ++revision, index))
							throw new InvalidOperationException("Could not synchronize the fleet vote.");
					}
					catch (Exception exception)
					{
						failed.TrySetException(exception);
					}
				}
				if (local != null && !replay)
				{
					if ((selectors[Array.IndexOf(players, local)] ?? NagatoCardSelectors.Local) is { } localSelector)
					{
						var selected = (await localSelector.GetSelectedCards(options, 1, 1)).Single();
						SubmitVote(options.ToList().IndexOf(selected));
					}
					else
						screen = NNagatoFleetVoteScreen.Show(options, players, local, ballot!.Votes, SubmitVote, election);
				}
				async Task<int[]> Finish()
				{
					var result = await NagatoHostChoiceSync.Resolve(source.Owner, id, async () =>
					{
						var final = await ballot!.Completed;
						ballot.Lock();
						return final.ToList();
					});
					return result.ToArray();
				}
				var finishing = Task.WhenAny(Finish(), failed.Task);
				var finished = screen == null ? await finishing : await finishing.WaitAsync(screen.Lifetime);
				votes = await finished;
				if (votes.Length != players.Length || votes.Any(vote => vote < -1 || vote >= options.Count))
					throw new InvalidOperationException("Invalid finalized fleet ballot.");
				ballot?.Lock();
				begun = false;
				await NagatoHostChoiceSync.Resume(choiceContext);
				if (CombatManager.Instance.IsOverOrEnding || source.Owner.Creature.IsDead || source.CombatState != combatState ||
					votes.All(vote => vote < 0))
					return -1;
				int[] candidates = GetWinningOptions(votes, options.Count);
				winner = SelectWinner(candidates, source);
				if (screen != null)
					await screen.AnimateResult(votes, candidates, winner,
						source.Owner.RunState.Rng.Seed + (ulong)source.Owner.RunState.ActFloor);
			}
			finally
			{
				if (ballot != null)
				{
					if (lobby != null)
						lobby.RemotePlayerDisconnected -= ballot.SkipDisconnected;
					ballot.Changed -= RefreshVotes;
					NagatoFleetVoteSync.End(source.Owner.NetId, id);
				}
				screen?.Close();
				if (begun)
					await NagatoHostChoiceSync.Resume(choiceContext);
			}
		}
		if (CombatManager.Instance.IsOverOrEnding || source.Owner.Creature.IsDead || source.CombatState != combatState)
			return -1;
		return winner;
	}

	private static int SelectWinner(int[] winners, CardModel source)
	{
		return winners.Length == 1 ? winners[0] : source.Owner.RunState.Rng.CombatCardSelection.NextItem(winners);
	}

	internal static int[] GetWinningOptions(IEnumerable<int> votes, int optionCount)
	{
		int[] counts = new int[optionCount];
		foreach (int vote in votes)
		{
			if (vote == -1)
				continue;
			if (vote < 0 || vote >= optionCount)
				throw new InvalidOperationException("Invalid fleet vote index.");
			counts[vote]++;
		}
		int highest = counts.Max();
		return Enumerable.Range(0, optionCount).Where(index => counts[index] == highest).ToArray();
	}
}
