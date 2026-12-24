using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.Audio;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.TestSupport;
using NagatoSpire2.NagatoSpire2Code.Acts;
using STS2RitsuLib.Audio;

namespace NagatoSpire2.NagatoSpire2Code.Audio;

public static class NagatoAudio
{
	private const string CharacterSelectVoiceChannel = "nagato_character_select_voice";
	private const string BankResource = "res://NagatoSpire2/sfx/Nagato.bank";
	private const string GuidResource = "res://NagatoSpire2/sfx/Nagato.guids.txt";
	private const string MirrorSeaMusicEvent = "event:/music/nagato_mirror_sea";
	private static readonly AudioPlaybackOptions MetaVoiceOptions = new()
	{
		UseVanillaRouting = false,
		Scope = AudioLifecycleScope.Combat,
		AllowFadeOutOnStop = false,
		Routing = new AudioRoutingOptions
		{
			Channel = "nagato_meta_voice",
			ChannelMode = AudioChannelMode.ReplaceExisting,
			AllowFadeOutOnReplace = false
		}
	};
	private static IAudioHandle? _characterSelectVoice;
	private static WeakReference<CombatState>? _mirrorSeaCombat;
	private static bool _registered;
	private static bool _warnedPlaybackFailure;
	private static bool _warnedReleaseFailure;

	public const string AttackEvent = "event:/sfx/nagato/attack";
	public const string CastEvent = "event:/sfx/nagato/cast";
	public const string DeathEvent = "event:/sfx/nagato/death";
	public const string MetaDeathEvent = "event:/sfx/nagato/meta_death";
	public const string ShipDeathEvent = "event:/sfx/enemy/enemy_attacks/punch_construct/punch_construct_die";
	public const string CharacterSelectEvent = "event:/sfx/nagato/character_select";
	public const string CombatStartEvent = "event:/sfx/nagato/combat_start";

	public const string CharacterTransitionEvent = "event:/sfx/nagato/character_transition";

	public static void PlayMetaVoice(string move)
	{
		if (TestMode.IsOff && !NonInteractiveMode.IsActive)
			GameFmod.Playback.PlayOneShot(AudioSource.Event($"event:/sfx/nagato/meta_{move}"), MetaVoiceOptions);
	}

	public static void PlayCharacterSelectVoice(float volume)
	{
		StopCharacterSelectVoice();
		// Do not lose a handle whose native release needs another cleanup attempt.
		if (_characterSelectVoice is not null)
			return;

		var playback = GameFmod.Playback.PlayOneShot(
			AudioSource.Event(CharacterSelectEvent),
			new AudioPlaybackOptions
			{
				Volume = volume,
				UseVanillaRouting = false,
				Scope = AudioLifecycleScope.Screen,
				AllowFadeOutOnStop = false,
				Routing = new AudioRoutingOptions
				{
					Channel = CharacterSelectVoiceChannel,
					ChannelMode = AudioChannelMode.ReplaceExisting,
					AllowFadeOutOnReplace = false
				}
			});
		_characterSelectVoice = playback.Handle;
		if ((!playback.Succeeded || _characterSelectVoice is null) && !_warnedPlaybackFailure)
		{
			_warnedPlaybackFailure = true;
			Godot.GD.PushWarning($"[NagatoSpire2] Character-select voice failed: {playback.Status} {playback.Message}");
		}
	}

	public static void StopCharacterSelectVoice()
	{
		if (_characterSelectVoice is null)
			return;
		_characterSelectVoice.Dispose();
		if (_characterSelectVoice.IsReleased)
		{
			_characterSelectVoice = null;
			_warnedReleaseFailure = false;
		}
		else if (!_warnedReleaseFailure)
		{
			_warnedReleaseFailure = true;
			Godot.GD.PushWarning("[NagatoSpire2] Character-select voice release failed; retaining the handle for cleanup retry.");
		}
	}

	public static void Register()
	{
		if (_registered)
			return;
		FmodStudioDeferredBankRegistration.RegisterBank(BankResource);
		FmodStudioDeferredBankRegistration.RegisterStudioGuidMappings(GuidResource);
		CombatManager.Instance.CombatBegan += StartMirrorSeaMusic;
		CombatManager.Instance.CombatEnded += StopMirrorSeaMusic;
		_registered = true;
	}

	private static void StartMirrorSeaMusic(CombatState combat)
	{
		if (TestMode.IsOn || NonInteractiveMode.IsActive || combat.RunState.Act is not MirrorSea ||
			combat.Encounter?.RoomType is not (RoomType.Elite or RoomType.Boss) ||
			NRunMusicController.Instance is not { } music || FmodStudioServer.TryCheckEventPath(MirrorSeaMusicEvent) != true)
			return;
		if (_mirrorSeaCombat != null && _mirrorSeaCombat.TryGetTarget(out var active) && active == combat)
			return;

		music.PlayCustomMusic(MirrorSeaMusicEvent);
		_mirrorSeaCombat = new WeakReference<CombatState>(combat);
	}

	private static void StopMirrorSeaMusic(CombatRoom room)
	{
		if (_mirrorSeaCombat == null || !_mirrorSeaCombat.TryGetTarget(out var active) || active != room.CombatState)
			return;

		_mirrorSeaCombat = null;
		NRunMusicController.Instance?.StopCustomMusic();
	}
}
