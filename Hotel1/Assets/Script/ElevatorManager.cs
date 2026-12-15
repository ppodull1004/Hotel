using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Hotel1.Flow;
using Hotel1.Notebook;
using Hotel1.Player;

namespace Hotel1.Elevator
{
    /// <summary>
    /// Coordinates elevator floor selection (keys 1-4) and floor-to-floor transitions.
    /// </summary>
    public class ElevatorManager : MonoBehaviour
    {
        [SerializeField] private FirstPersonController player;
        [SerializeField] private CaseNotebookController notebook;
        [SerializeField] private DocumentViewerController documentViewer;
        [SerializeField] private CaseFinaleController finale;
        [SerializeField] private List<ElevatorCab> cabs = new List<ElevatorCab>();
        [SerializeField] private int startingFloor = 1;
        [SerializeField] private float arrivalOpenDelay = 0.2f;

        private readonly Dictionary<int, ElevatorCab> _cabsByFloor = new Dictionary<int, ElevatorCab>();
        private ElevatorCab _activeCab;
        private bool _isTransitioning;
        private int _currentFloor;

        public bool IsPlayerInElevator => _activeCab != null;
        public bool IsTransitioning => _isTransitioning;
        public int CurrentFloor => _activeCab != null ? _activeCab.FloorNumber : _currentFloor;

        private void Awake()
        {
            if (player == null)
            {
                player = FindFirstObjectByType<FirstPersonController>();
            }
            if (notebook == null)
            {
                notebook = FindFirstObjectByType<CaseNotebookController>();
            }
            if (documentViewer == null)
            {
                documentViewer = FindFirstObjectByType<DocumentViewerController>();
            }

            if (cabs.Count == 0)
            {
                cabs.AddRange(FindObjectsByType<ElevatorCab>(FindObjectsSortMode.None));
            }

            _cabsByFloor.Clear();
            foreach (ElevatorCab cab in cabs)
            {
                if (cab == null)
                {
                    continue;
                }
                _cabsByFloor[cab.FloorNumber] = cab;
            }
        }

        private void Start()
        {
            _currentFloor = startingFloor;
            foreach (ElevatorCab cab in cabs)
            {
                if (cab == null)
                {
                    continue;
                }

                if (cab.FloorNumber == startingFloor)
                {
                    cab.SnapOpen();
                }
                else
                {
                    cab.SnapClosed();
                }
            }
        }

        private void Update()
        {
            if (!_isTransitioning)
            {
                RefreshActiveCabFromPlayerPosition();
            }

            if (_activeCab == null || _isTransitioning)
            {
                return;
            }

            if (GameFlowController.IsGameplayBlocked ||
                (finale != null && finale.BlocksInput) ||
                (notebook != null && notebook.IsOpen) ||
                (documentViewer != null && documentViewer.IsOpen))
            {
                return;
            }

            int requestedFloor = ReadFloorKeyInput();
            if (requestedFloor > 0)
            {
                RequestFloor(requestedFloor);
            }
        }

        public void RefreshActiveCabFromPlayerPosition()
        {
            if (player == null)
            {
                _activeCab = null;
                return;
            }

            Vector3 pos = player.transform.position;
            foreach (ElevatorCab cab in cabs)
            {
                if (cab != null && cab.ContainsPosition(pos))
                {
                    _activeCab = cab;
                    _currentFloor = cab.FloorNumber;
                    return;
                }
            }

            _activeCab = null;
        }

        public bool RequestFloor(int targetFloor)
        {
            if (finale != null && finale.BlocksInput) return false;
            if (!_isTransitioning)
            {
                RefreshActiveCabFromPlayerPosition();
            }

            if (_activeCab == null || _isTransitioning)
            {
                return false;
            }

            if (targetFloor == _activeCab.FloorNumber)
            {
                return false;
            }

            if (!_cabsByFloor.TryGetValue(targetFloor, out ElevatorCab destCab) || destCab == null)
            {
                return false;
            }

            StartCoroutine(TravelRoutine(_activeCab, destCab));
            return true;
        }

        private IEnumerator TravelRoutine(ElevatorCab originCab, ElevatorCab destCab)
        {
            _isTransitioning = true;

            if (player != null)
            {
                player.SetMovementEnabled(false);
            }

            destCab.SnapClosed();

            yield return StartCoroutine(originCab.CloseDoor());

            if (player != null)
            {
                player.TeleportTo(destCab.ArrivalPoint.position);
            }

            _activeCab = destCab;
            _currentFloor = destCab.FloorNumber;

            if (arrivalOpenDelay > 0f)
            {
                yield return new WaitForSeconds(arrivalOpenDelay);
            }

            yield return StartCoroutine(destCab.OpenDoor());

            if (player != null)
            {
                player.SetMovementEnabled(true);
            }

            _isTransitioning = false;
        }

        private static int ReadFloorKeyInput()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null)
            {
                return 0;
            }

            if (kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame) return 1;
            if (kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame) return 2;
            if (kb.digit3Key.wasPressedThisFrame || kb.numpad3Key.wasPressedThisFrame) return 3;
            if (kb.digit4Key.wasPressedThisFrame || kb.numpad4Key.wasPressedThisFrame) return 4;
            return 0;
        }

        private void OnGUI()
        {
            if (_activeCab == null || GameFlowController.IsGameplayBlocked || (finale != null && finale.IsOpen))
            {
                return;
            }

            const float width = 340f;
            const float height = 56f;
            Rect boxRect = new Rect((Screen.width - width) * 0.5f, Screen.height - height - 32f, width, height);

            GUI.Box(boxRect, string.Empty);

            GUIStyle style = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 15,
                fontStyle = FontStyle.Bold,
                normal = { textColor = Color.white }
            };

            string text = _isTransitioning
                ? $"엘리베이터 이동 중... (현재 {_activeCab.FloorNumber}F)"
                : $"현재 층: {_activeCab.FloorNumber}F  |  층 선택: [1] [2] [3] [4]";

            GUI.Label(boxRect, text, style);
        }
    }
}
