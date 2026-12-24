// Run once with fmodstudiocl -script create-events.js Nagato.fspro.
// The project retains the game's mixer GUIDs but publishes only Nagato.bank.
if (studio.project.lookup("bank:/Nagato"))
    throw new Error("Nagato events already exist; rebuild with build-bank.ps1 instead.");
var bank = studio.project.create("Bank");
bank.name = "Nagato";
bank.folder = studio.project.workspace.masterBankFolder;
var folder = studio.project.create("EventFolder");
folder.name = "nagato";
folder.folder = studio.project.lookup("event:/sfx");
var files = [
    ["attack", "Nagato_attacksfx.mp3"],
    ["cast", "Nagato_castsfx.mp3"],
    ["death", "Nagato_deathsfx.mp3"],
    ["character_select", "Nagato_character_select.mp3"],
    ["character_transition", "Nagato_character_transition.mp3"],
    ["combat_start", "Nagato_opensfx.mp3"],
    ["meta_veil", "Nagato_meta_veil.mp3"],
    ["meta_retreat", "Nagato_meta_retreat.mp3"],
    ["meta_twin_salvo", "Nagato_meta_twin_salvo.mp3"],
    ["meta_breach", "Nagato_meta_breach.mp3"],
    ["meta_death", "Nagato_meta_death.mp3"],
    ["meta_breakwater", "Nagato_meta_breakwater.mp3"]
];
for (var i = 0; i < files.length; ++i) {
    var sourceRoot = studio.project.filePath.replace(/[^\/\\]+$/, "") + "Assets/";
    var asset = studio.project.importAudioFile(sourceRoot + files[i][1]);
    if (!asset) throw new Error("Could not import " + files[i][1]);
    var event = studio.project.workspace.addEvent(files[i][0], false);
    event.folder = folder;
    event.relationships.banks.add(bank);
    event.mixerInput.output = studio.project.lookup("bus:/master/sfx");
    // Unity gain; the game's SFX/master buses control playback volume.
    event.mixer.masterBus.volume = 0;
    var track = event.addGroupTrack("Voice");
    var sound = track.addSound(event.timeline, "SingleSound", 0, asset.length);
    sound.audioFile = asset;
    console.log("Created " + files[i][0] + " (" + asset.length + " s)");
}
var musicFolder = studio.project.create("EventFolder");
musicFolder.name = "music";
musicFolder.folder = studio.project.lookup("event:/sfx").folder;
var musicAsset = studio.project.importAudioFile(studio.project.filePath.replace(/[^\/\\]+$/, "") + "Assets/Nagato_mirror_sea.wav");
musicAsset.isStreaming = true;
var music = studio.project.workspace.addEvent("nagato_mirror_sea", false);
music.folder = musicFolder;
music.relationships.banks.add(bank);
music.mixerInput.output = studio.project.lookup("bus:/master/music");
music.mixer.masterBus.volume = -9.5;
var musicTrack = music.addGroupTrack("Mirror Sea");
musicTrack.addSound(music.timeline, "SingleSound", 0, musicAsset.length).audioFile = musicAsset;
music.addMarkerTrack().addRegion(0, musicAsset.length, "Mirror Sea", studio.project.regionLoopMode.Looping);
console.log("Saving Nagato project");
if (!studio.project.save()) throw new Error("Could not save Nagato FMOD project");
