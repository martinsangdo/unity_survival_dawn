using UnityEngine;
namespace Torchlight
{
    public class CameraPanController : MonoBehaviour
    {
        public GameManager game;
        Camera cam;
        Vector2 target, start, previous;
        bool held, drag;
        float pinchDistance;
        bool multiTouch;

        void Awake()
        {
            cam = GetComponent<Camera>();
            cam.orthographicSize = 7f;
        }

        void UpdatePinch()
        {
            held = false;
            if (Input.touchCount != 2)
            {
                pinchDistance = 0;
                return;
            }
            Touch a = Input.GetTouch(0), b = Input.GetTouch(1);
            float distance = Vector2.Distance(a.position, b.position);
            if (!multiTouch || a.phase == TouchPhase.Began || b.phase == TouchPhase.Began)
            {
                pinchDistance = game.hud.WorldArea(a.position) && game.hud.WorldArea(b.position)
                    ? distance : 0;
                return;
            }
            if (pinchDistance <= 0 || a.phase == TouchPhase.Ended || b.phase == TouchPhase.Ended ||
                a.phase == TouchPhase.Canceled || b.phase == TouchPhase.Canceled) return;

            distance = Mathf.Max(1f, distance);
            cam.orthographicSize = Mathf.Clamp(cam.orthographicSize * pinchDistance / distance, 4f, 12f);
            pinchDistance = distance;
        }

        public void SnapToCampfire() => target = game.fire.transform.position;
        // Project after camera motion so the beacon stays under the cursor during a pan.
        void LateUpdate()
        {
            if (game.mode != 1) return;
            bool touch = Input.touchCount == 1;
            Vector2 p = touch ? Input.GetTouch(0).position : (Vector2)Input.mousePosition;
            if (!game.Running || !Application.isFocused || Input.touchCount > 1 ||
                (touch ? !held : !Input.mousePresent || Application.isMobilePlatform) ||
                !Screen.safeArea.Contains(p) || !game.hud.WorldArea(p))
            {
                game.hud.HideBeacon();
                return;
            }
            game.hud.PreviewBeacon(cam.ScreenToWorldPoint(p), !touch);
        }
        void Update()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (Application.isFocused && Input.GetKeyDown(KeyCode.Escape))
            {
                held = multiTouch = false;
                if (game.Running && !game.hud.MenuOpen && game.mode == 1)
                    game.hud.CancelPlacement();
                else
                    Application.Quit();
                return;
            }
#endif
            if (!game.Running || game.hud.MenuOpen || !Application.isFocused)
            {
                held = multiTouch = false;
                return;
            }
            if (Input.touchCount > 1)
            {
                UpdatePinch();
                multiTouch = true;
            }
            else
            {
                multiTouch = false;
                UpdatePointer();
            }

            float half = game.night.size * .5f;
            // Wide phones reach the horizontal map edge first.
            // The tutorial locks panning, so keep its tree clear of the status bar.
            float requested = game.Guide.Active ? Mathf.Max(7f, cam.orthographicSize) : cam.orthographicSize;
            float height = Mathf.Min(requested, half / Mathf.Max(1f, cam.aspect));
            cam.orthographicSize = height;
            float x = Mathf.Max(0, half - height * cam.aspect);
            float y = Mathf.Max(0, half - height);
            target = new Vector2(Mathf.Clamp(target.x, -x, x), Mathf.Clamp(target.y, -y, y));
            Vector3 position = Vector3.Lerp(transform.position, new Vector3(target.x, target.y, -10),
                1 - Mathf.Exp(-16 * Time.deltaTime));
            // Zooming out at an edge can put the current camera outside the new bounds.
            transform.position = new Vector3(Mathf.Clamp(position.x, -x, x), Mathf.Clamp(position.y, -y, y), position.z);
        }

        void UpdatePointer()
        {
            bool touch = Input.touchCount == 1;
            Vector2 p = touch ? Input.GetTouch(0).position : (Vector2)Input.mousePosition;
            if (game.mode == 1 && (Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.Escape)))
            {
                held = false;
                game.hud.CancelPlacement();
                return;
            }
            if (touch ? Input.GetTouch(0).phase == TouchPhase.Began : Input.GetMouseButtonDown(0))
            {
                held = game.hud.WorldArea(p);
                drag = false; start = previous = p;
            }
            if (held)
            {
                // Touch placement follows the finger until release. Mouse drags still pan.
                if (!(touch && game.mode == 1)) drag |= (p - start).magnitude > Screen.height * .009f;
                if (drag && !game.Guide.Active) target += (previous - p) * (2f * cam.orthographicSize / Screen.height);
                previous = p;
                if (touch ? Input.GetTouch(0).phase == TouchPhase.Canceled : false) held = false;
                if (held && (touch ? Input.GetTouch(0).phase == TouchPhase.Ended : !Input.GetMouseButton(0)))
                {
                    held = false;
                    if (!drag && game.hud.WorldArea(p)) game.Tap(cam.ScreenToWorldPoint(p));
                }
            }
        }
    }
}
