using UnityEngine;
namespace Torchlight
{
    public class CameraPanController : MonoBehaviour
    {
        public GameManager game;
        Camera cam;
        Vector2 target, start, previous;
        bool held, drag;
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
            if (!cam) cam = GetComponent<Camera>();
            bool touch = Input.touchCount == 1;
            Vector2 p = touch ? Input.GetTouch(0).position : (Vector2)Input.mousePosition;
            if (!game.Running || Input.touchCount > 1) { held = false; return; }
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
                if (drag && !game.Guide.Active) target += (previous - p) * (13f / Screen.height);
                previous = p;
                if (touch ? Input.GetTouch(0).phase == TouchPhase.Canceled : false) held = false;
                if (held && (touch ? Input.GetTouch(0).phase == TouchPhase.Ended : !Input.GetMouseButton(0)))
                {
                    held = false;
                    if (!drag && game.hud.WorldArea(p)) game.Tap(cam.ScreenToWorldPoint(p));
                }
            }
            float half = game.night.size * .5f;
            float x = Mathf.Max(0, half - 6.5f * cam.aspect);
            target = new Vector2(Mathf.Clamp(target.x, -x, x), Mathf.Clamp(target.y, 6.5f - half, half - 6.5f));
            transform.position = Vector3.Lerp(transform.position, new Vector3(target.x, target.y, -10), 1 - Mathf.Exp(-16 * Time.deltaTime));
        }
    }
}
