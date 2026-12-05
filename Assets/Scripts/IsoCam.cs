using UnityEngine;

namespace Yonkers
{
    public class IsoCam : MonoBehaviour
    {
        public Vector3 focus;
        public float distance = 46f;
        public float pitch = 36f;
        public float yaw = 45f;
        public float shake;
        float zoomTarget = -1f;
        Camera cam;

        public Camera Cam { get { return cam != null ? cam : cam = GetComponent<Camera>(); } }

        public void Snap(Vector3 point)
        {
            focus = point;
            Apply();
        }

        public void Shake(float amount)
        {
            if (amount > shake) shake = amount;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            Vector3 right = transform.right;
            right.y = 0f;
            if (right.sqrMagnitude > 0.001f) right.Normalize();
            Vector3 fwd = transform.forward;
            fwd.y = 0f;
            if (fwd.sqrMagnitude > 0.001f) fwd.Normalize();

            Vector3 move = Vector3.zero;
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) move += fwd;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) move -= fwd;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) move += right;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) move -= right;
            if (Input.GetMouseButton(2))
            {
                move -= right * Input.GetAxis("Mouse X") * 1.1f;
                move -= fwd * Input.GetAxis("Mouse Y") * 1.1f;
            }
            if (GameRoot.I != null && GameRoot.I.meta != null && GameRoot.I.meta.edgeOff == 0)
            {
                Vector3 mouse = Input.mousePosition;
                if (mouse.x >= 0f && mouse.x <= Screen.width && mouse.y >= 0f && mouse.y <= Screen.height)
                {
                    if (mouse.x < 16f) move -= right;
                    if (mouse.x > Screen.width - 16f) move += right;
                    if (mouse.y < 16f) move -= fwd;
                    if (mouse.y > Screen.height - 16f) move += fwd;
                }
            }
            focus += move * 34f * dt;
            if (zoomTarget < 0f) zoomTarget = distance;
            zoomTarget = Mathf.Clamp(zoomTarget - Input.GetAxis("Mouse ScrollWheel") * 54f, 22f, 120f);
            distance = Mathf.MoveTowards(distance, zoomTarget, 90f * dt);
            shake = Mathf.MoveTowards(shake, 0f, dt * 2.4f);

            focus.x = Mathf.Clamp(focus.x, 4f, GameConfig.Width - 4f);
            focus.z = Mathf.Clamp(focus.z, 4f, GameConfig.Height - 4f);
            focus.y = 0f;
            Apply();
        }

        public void Apply()
        {
            if (cam == null) cam = GetComponent<Camera>();
            Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
            transform.rotation = rot;
            Vector3 pos = focus - rot * Vector3.forward * distance;
            if (shake > 0.001f) pos += Random.insideUnitSphere * shake;
            transform.position = pos;
            cam.fieldOfView = 32f;
            cam.nearClipPlane = 0.2f;
            cam.farClipPlane = 260f;
            RenderSettings.fogStartDistance = distance * 1.05f;
            RenderSettings.fogEndDistance = distance * 2.8f;
        }
    }
}
