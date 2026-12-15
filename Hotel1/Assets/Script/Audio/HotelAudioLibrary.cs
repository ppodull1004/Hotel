using UnityEngine;

namespace Hotel1.Audio
{
    public enum HotelBgmTrack
    {
        None,
        MainMenu,
        Intro,
        Exploration,
        Tension,
        Report,
        EndingTrue,
        EndingNormal,
        EndingBad
    }

    public enum HotelAmbienceZone
    {
        None,
        Lobby,
        Laundry,
        Floor2,
        Floor3,
        Floor4,
        Room404,
        Elevator
    }

    public enum FootstepSurface
    {
        Carpet,
        Tile,
        Wood,
        Metal
    }

    [CreateAssetMenu(fileName = "HotelAudioLibrary", menuName = "THE LAST ROOM/Audio Library")]
    public sealed class HotelAudioLibrary : ScriptableObject
    {
        [Header("Space Ambience Loops")]
        public AudioClip ambLobby;
        public AudioClip ambLaundry;
        public AudioClip ambFloor2;
        public AudioClip ambFloor3;
        public AudioClip ambFloor4;
        public AudioClip ambRoom404;
        public AudioClip ambElevatorIdle;

        [Header("BGM & Tension Layers")]
        public AudioClip bgmMainMenu;
        public AudioClip bgmIntro;
        public AudioClip bgmExploration;
        public AudioClip bgmTension;
        public AudioClip bgmReport;
        public AudioClip bgmEndingTrue;
        public AudioClip bgmEndingNormal;
        public AudioClip bgmEndingBad;

        [Header("Footsteps (3 variations per surface)")]
        public AudioClip[] footstepsCarpet;
        public AudioClip[] footstepsTile;
        public AudioClip[] footstepsWood;
        public AudioClip[] footstepsMetal;

        [Header("Interaction, UI, Elevator & Safe SFX")]
        public AudioClip sfxServiceBell;
        public AudioClip sfxPaperRustle;
        public AudioClip sfxNotebookOpen;
        public AudioClip sfxNotebookClose;
        public AudioClip sfxPageFlip;
        public AudioClip sfxClueAcquired;
        public AudioClip sfxDeductionMatch;
        public AudioClip sfxUiHover;
        public AudioClip sfxUiClick;
        public AudioClip sfxUiCancel;
        public AudioClip sfxReportSubmit;
        public AudioClip sfxElevButton;
        public AudioClip sfxElevDoorClose;
        public AudioClip sfxElevDoorOpen;
        public AudioClip sfxElevMoveLoop;
        public AudioClip sfxElevArriveBell;
        public AudioClip sfxSafeKey;
        public AudioClip sfxSafeDelete;
        public AudioClip sfxSafeError;
        public AudioClip sfxSafeUnlock;
        public AudioClip sfxSafeDoorOpen;
        public AudioClip sfxFrontPhoneClick;
        public AudioClip sfxDoorHandle;

        [Header("Official Horror Event Clips (H01-H10)")]
        public AudioClip hrrLaundryCartRoll;
        public AudioClip hrrKeysJingle;
        public AudioClip hrrTripleKnock;
        public AudioClip hrrPaperShuffleGhost;
        public AudioClip hrrPhoneRing304;
        public AudioClip hrrPhoneStaticVoice;
        public AudioClip hrrHeavyDragCorridor;
        public AudioClip hrrWallThud403;
        public AudioClip hrrShadowStinger404;
        public AudioClip hrrFootstepsBehind;

        public AudioClip GetAmbienceClip(HotelAmbienceZone zone)
        {
            return zone switch
            {
                HotelAmbienceZone.Lobby => ambLobby,
                HotelAmbienceZone.Laundry => ambLaundry,
                HotelAmbienceZone.Floor2 => ambFloor2,
                HotelAmbienceZone.Floor3 => ambFloor3,
                HotelAmbienceZone.Floor4 => ambFloor4,
                HotelAmbienceZone.Room404 => ambRoom404,
                HotelAmbienceZone.Elevator => ambElevatorIdle,
                _ => null
            };
        }

        public AudioClip GetBgmClip(HotelBgmTrack track)
        {
            return track switch
            {
                HotelBgmTrack.MainMenu => bgmMainMenu,
                HotelBgmTrack.Intro => bgmIntro,
                HotelBgmTrack.Exploration => bgmExploration,
                HotelBgmTrack.Tension => bgmTension,
                HotelBgmTrack.Report => bgmReport,
                HotelBgmTrack.EndingTrue => bgmEndingTrue,
                HotelBgmTrack.EndingNormal => bgmEndingNormal,
                HotelBgmTrack.EndingBad => bgmEndingBad,
                _ => null
            };
        }

        public AudioClip[] GetFootsteps(FootstepSurface surface)
        {
            return surface switch
            {
                FootstepSurface.Tile => footstepsTile,
                FootstepSurface.Wood => footstepsWood,
                FootstepSurface.Metal => footstepsMetal,
                _ => footstepsCarpet
            };
        }
    }
}
