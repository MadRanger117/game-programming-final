using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace ZombieEscape
{
    public enum GameState { Menu, Playing, Paused, Reading, GameOver, Victory }

    /// <summary>
    /// Owns the high-level game state, the speedrun timer, pause/restart flow and cursor locking.
    /// Restart reloads the scene, which rebuilds every system from scratch (doors, puzzles, waves, items).
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager I { get; private set; }

        /// <summary>Set before a reload to go straight into gameplay instead of the main menu.</summary>
        public static bool SkipMenuOnLoad;

        public GameState State { get; private set; } = GameState.Menu;
        public float ElapsedTime { get; private set; }
        public bool NewBestTime { get; private set; }
        public int LastStateChangeFrame { get; private set; } = -1;
        /// <summary>True while the ending plays: no pausing, the timer is frozen.</summary>
        public bool CinematicLock { get; private set; }

        public void BeginCinematic() { CinematicLock = true; }

        public FirstPersonController Player;
        public PlayerInteractor Interactor;
        public PlayerHealth Health;

        public event Action<GameState> StateChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { I = null; SkipMenuOnLoad = false; }

        void Awake()
        {
            I = this;
            GameSettings.Apply();
        }

        void OnDestroy() { if (I == this) I = null; }

        void Update()
        {
            if (State == GameState.Playing && !CinematicLock) ElapsedTime += Time.deltaTime;

            var kb = Keyboard.current;
            if (kb == null || LastStateChangeFrame == Time.frameCount || CinematicLock) return;
            if (kb.escapeKey.wasPressedThisFrame)
            {
                if (State == GameState.Playing) Pause();
                else if (State == GameState.Paused) Resume();
            }
        }

        public void ShowMenu() => SetState(GameState.Menu);

        public void StartGame()
        {
            ElapsedTime = 0f;
            SetState(GameState.Playing);
        }

        public void Pause() { if (State == GameState.Playing) SetState(GameState.Paused); }
        public void Resume() { if (State == GameState.Paused || State == GameState.Reading) SetState(GameState.Playing); }
        public void BeginReading() { if (State == GameState.Playing) SetState(GameState.Reading); }
        public void EndReading() { if (State == GameState.Reading) SetState(GameState.Playing); }

        public void GameOver()
        {
            if (State != GameState.Playing && State != GameState.Reading) return;
            SetState(GameState.GameOver);
        }

        public void Victory()
        {
            if (State != GameState.Playing) return;
            float best = GameSettings.BestTime;
            NewBestTime = best < 0 || ElapsedTime < best;
            if (NewBestTime) GameSettings.BestTime = ElapsedTime;
            SetState(GameState.Victory);
        }

        public void Restart()
        {
            SkipMenuOnLoad = true;
            Reload();
        }

        public void ToMainMenu()
        {
            SkipMenuOnLoad = false;
            Reload();
        }

        public void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void Reload()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        void SetState(GameState s)
        {
            State = s;
            LastStateChangeFrame = Time.frameCount;
            switch (s)
            {
                case GameState.Playing:
                case GameState.Menu:
                    Time.timeScale = 1f; break;
                case GameState.Reading:
                    // The world keeps moving, but very slowly: reading a clue is fair, not free.
                    Time.timeScale = 0.15f; break;
                default:
                    Time.timeScale = 0f; break;
            }
            bool locked = s == GameState.Playing;
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
            StateChanged?.Invoke(s);
        }

        public bool IsWorldActive => State == GameState.Playing || State == GameState.Reading;
    }
}
