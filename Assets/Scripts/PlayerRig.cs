using UnityEngine;

namespace L7it
{
    public class PlayerRig : MonoBehaviour
    {
        public Transform Body;
        public Animator Anim;
        public Camera Cam;

        public float WalkSpeed = 2.2f;
        public float RunSpeed = 5.4f;
        public float Speed;

        // camera rig
        public float Yaw = 0f;
        public float Pitch = 18f;
        public float Dist = 2.6f;
        int _logFrames;
        public float Height = 2.05f;

        // Capture-rig poses for checking texture tiling at ground level. Nothing sets this in
        // play: scripts/shoot.js presses 7 (centre road) or 8 (derb), which flips this.
        public int GroundShot;

        // photo mode (driven by Hud)
        public bool PhotoMode;
        public bool FreeCamera;
        public float PhotoDist = 5f;
        public float PhotoYaw = 0f;
        public float PhotoPitch = 6f;
        public float PhotoFov = 60f;
        public Vector3 FreePos;
        public bool Frozen;        // options open
        public bool HeadBob = true;
        public bool CameraSway = true;

        // Conversation camera: one camera for every scene in the game.
        public bool Conversation;
        public Transform ConversationTarget;
        float _handheld;
        float _bobT;
        float _freeYaw, _freePitch;

        Vector3 _camPos;
        bool _camInit;
        float _targetY;

        public void Init()
        {
            Cam = Camera.main;
            if (Cam == null)
            {
                var go = new GameObject("MainCamera");
                go.tag = "MainCamera";
                Cam = go.AddComponent<Camera>();
                go.AddComponent<AudioListener>();
            }
            Cam.fieldOfView = 55f;
            Cam.nearClipPlane = 0.12f;
            Cam.farClipPlane = 600f;
            Cam.allowHDR = true;
            _targetY = transform.position.y;
            _camPos = transform.position - Vector3.forward * Dist + Vector3.up * Height;
            _camInit = true;
            FreePos = _camPos;
        }

        public void Tick(Vector2 move, bool run, Vector2 look, float dt)
        {
            if (Input.GetKeyDown(KeyCode.Alpha7)) GroundShot = GroundShot == 1 ? 0 : 1;
            if (Input.GetKeyDown(KeyCode.Alpha8)) GroundShot = GroundShot == 2 ? 0 : 2;
            if (Frozen) return;
            if (PhotoMode && FreeCamera)
            {
                TickFreeCamera(move, run, look, dt);
                return;
            }

            // camera orbit
            Yaw += look.x;
            Pitch = Mathf.Clamp(Pitch - look.y, -25f, 62f);

            var rot = Quaternion.Euler(Pitch, Yaw, 0f);
            var fwd = rot * Vector3.forward;
            fwd.y = 0f;
            fwd.Normalize();
            var right = Vector3.Cross(Vector3.up, fwd) * -1f;

            var dir = fwd * move.y + right * move.x;
            if (dir.sqrMagnitude > 1f) dir.Normalize();

            bool moving = dir.sqrMagnitude > 0.002f;
            float target = moving ? (run ? RunSpeed : WalkSpeed) : 0f;
            Speed = Mathf.MoveTowards(Speed, target, (run ? 14f : 9f) * dt);

            if (moving)
            {
                var want = Quaternion.LookRotation(dir, Vector3.up);
                Body.rotation = Quaternion.Slerp(Body.rotation, want, 10f * dt);
                transform.position += dir * Speed * dt;
            }
            else
            {
                transform.position += Body.forward * Speed * dt * 0.35f;
            }

            // stay on the street, step up onto the pavements
            var p = transform.position;
            bool inRoomZone = World.RoomBuilt && p.z > World.RoomZ0 + 0.5f && p.z < World.RoomZ1 - 0.5f;
            float minX = inRoomZone ? World.RoomX + 0.8f : -World.FacadeX + 0.9f;
            p.x = Mathf.Clamp(p.x, minX, World.FacadeX - 0.9f);
            p.z = Mathf.Clamp(p.z, World.ZMin + 3f, World.ZMax - 3f);
            if (p.x < -World.FacadeX + 0.2f)
                p.z = Mathf.Clamp(p.z, World.RoomZ0 + 0.7f, World.RoomZ1 - 0.7f);
            float wantY = Mathf.Abs(p.x) > World.RoadHalf ? World.SidewalkY : 0f;
            _targetY = Mathf.Lerp(_targetY, wantY, 10f * dt);
            p.y = _targetY;
            transform.position = p;

            if (Anim != null)
            {
                Anim.SetFloat("speed", Mathf.Clamp01(Speed / RunSpeed));
                Anim.SetBool("run", Speed > WalkSpeed + 0.4f);
            }
        }

        void TickFreeCamera(Vector2 move, bool run, Vector2 look, float dt)
        {
            _freeYaw += look.x;
            _freePitch = Mathf.Clamp(_freePitch - look.y, -80f, 80f);
            var rot = Quaternion.Euler(_freePitch, _freeYaw, 0f);
            float sp = (run ? 12f : 4.5f) * dt;
            FreePos += rot * new Vector3(move.x * sp, 0f, move.y * sp);
            if (move.y == 0f && move.x == 0f) { }
            FreePos.y = Mathf.Max(0.35f, FreePos.y);
            Cam.transform.position = FreePos;
            Cam.transform.rotation = rot;
            Cam.fieldOfView = PhotoFov;
        }

        public void LateUpdate()
        {
            if (Cam == null) return;

            if (GroundShot != 0)
            {
                // Ground level, looking along the street: the frame the texture pass is judged on.
                Vector3 gp = GroundShot == 1 ? new Vector3(0f, 1.10f, -18f) : new Vector3(0f, 1.10f, -57f);
                Cam.transform.position = gp;
                Cam.transform.rotation = Quaternion.Euler(3f, 0f, 0f);
                Cam.fieldOfView = 55f;
                return;
            }

            if (Conversation)
            {
                TickConversation();
                return;
            }

            if (PhotoMode)
            {
                if (FreeCamera)
                {
                    Cam.fieldOfView = PhotoFov;
                    return;
                }
                var rot = Quaternion.Euler(PhotoPitch, PhotoYaw, 0f);
                var focus = transform.position + Vector3.up * 1.45f;
                var want = focus - rot * Vector3.forward * PhotoDist;
                want.x = Mathf.Clamp(want.x, -World.FacadeX + 0.7f, World.FacadeX - 0.7f);
                want.y = Mathf.Max(0.6f, want.y);
                Cam.transform.position = Vector3.Lerp(Cam.transform.position, want, 12f * Time.unscaledDeltaTime);
                Cam.transform.rotation = rot;
                Cam.fieldOfView = PhotoFov;
                return;
            }

            Cam.fieldOfView = Mathf.Lerp(Cam.fieldOfView, 55f, 8f * Time.deltaTime);

            var r = Quaternion.Euler(Pitch, Yaw, 0f);
            var target = transform.position + Vector3.up * Height - r * Vector3.forward * Dist;
            target.x = Mathf.Clamp(target.x, -World.FacadeX + 0.7f, World.FacadeX - 0.7f);
            target.y = Mathf.Max(0.55f, target.y);
            // Keep the camera out of walls: pull it in when something sits between the head
            // and where the camera wants to be. This is what broke the morning beat, where the
            // camera ended up inside the classroom wall.
            var head = transform.position + Vector3.up * Height;
            var ray = target - head;
            float len = ray.magnitude;
            if (len > 0.05f)
            {
                var hits = Physics.RaycastAll(head, ray / len, len, ~0, QueryTriggerInteraction.Ignore);
                float nearest = len;
                for (int i = 0; i < hits.Length; i++)
                {
                    if (hits[i].collider == null) continue;
                    if (hits[i].collider.transform.IsChildOf(transform)) continue;
                    if (hits[i].distance < nearest) nearest = hits[i].distance;
                }
                if (nearest < len - 0.01f)
                {
                    // A wall between the head and the camera: put the camera on the near side of
                    // it, never through it. The old minimum pull-back was the bug: it forced 1.6 m
                    // whatever the wall said, so a wall 0.3 m behind the head became a camera
                    // 1.6 m back, inside the building, with a vertical lift that was not enough to
                    // clear it. At spawn that buried the camera in the road and the frame was dirt.
                    float want = Mathf.Max(0.35f, nearest - 0.25f);
                    target = head + ray / len * want;
                    // Whatever still overlaps the camera pushes it out along that surface's
                    // normal, not upwards: a wall to the side moves the camera sideways, the
                    // player's own body pushes it clear of the back.
                    var cols = Physics.OverlapSphere(target, 0.30f, ~0, QueryTriggerInteraction.Ignore);
                    for (int i = 0; i < cols.Length; i++)
                    {
                        var c = cols[i];
                        if (c == null) continue;
                        if (c.transform == transform || c.transform.IsChildOf(transform)) continue;
                        var p = c.ClosestPoint(target);
                        var d = target - p;
                        float m = d.magnitude;
                        if (m > 0.0001f && m < 0.30f) target += d / m * (0.30f - m);
                    }
                }
            }

            if (!_camInit) { _camPos = target; _camInit = true; }
            _camPos = Vector3.Lerp(_camPos, target, 9f * Time.deltaTime);

            // Head bob and camera sway: small, switchable in the options screen.
            var bob = Vector3.zero;
            if (HeadBob && Speed > 0.05f)
            {
                _bobT += Time.deltaTime * (4.2f + Speed * 1.1f);
                bob = Vector3.up * (Mathf.Sin(_bobT * 2f) * 0.022f * Mathf.Clamp01(Speed / WalkSpeed));
            }
            var sway = CameraSway ? new Vector3(Mathf.Sin(_bobT * 0.7f) * 0.012f, 0f, 0f) : Vector3.zero;
            if (++_logFrames % 90 == 0)
                Debug.Log("[L7it] rig pos=" + transform.position.x.ToString("0.0") + "," + transform.position.z.ToString("0.0")
                          + " yaw=" + Yaw.ToString("0.0") + " dist=" + Dist.ToString("0.0")
                          + " cam=" + Cam.transform.position.x.ToString("0.0") + "," + Cam.transform.position.y.ToString("0.0") + "," + Cam.transform.position.z.ToString("0.0"));
            Cam.transform.position = _camPos + bob;
            var look = (transform.position + Vector3.up * Height) - (_camPos + bob);
            Cam.transform.rotation = Quaternion.LookRotation(look) * Quaternion.Euler(sway.y, sway.x, sway.z);
        }

        // Start a conversation on this person. Shoulder, eye height, 50mm, a very light
        // handheld, and no cut inside a line: the camera never jumps while someone is talking.
        public void Focus(Transform target)
        {
            Conversation = true;
            ConversationTarget = target;
            _handheld = 0f;
        }

        public void Clear()
        {
            Conversation = false;
            ConversationTarget = null;
        }

        void TickConversation()
        {
            if (Cam == null) return;

            // 50mm on a 35mm frame is about 40 degrees across; on a phone held landscape the
            // vertical figure that reads the same is about 24. We sit a touch wider at 30 so two
            // heads and both shoulders fit without cropping.
            Cam.fieldOfView = Mathf.Lerp(Cam.fieldOfView, 30f, 6f * Time.unscaledDeltaTime);

            var me = transform.position + Vector3.up * 1.62f;
            var other = ConversationTarget != null
                ? ConversationTarget.position + Vector3.up * 1.62f
                : me + transform.forward * 2f;

            var line = other - me;
            line.y = 0f;
            if (line.sqrMagnitude < 0.01f) line = transform.forward;
            line.Normalize();
            var side = Vector3.Cross(Vector3.up, line);

            // Over the right shoulder, a step back, at eye height; look a third of the way from
            // the other person's face back toward the player so both read in frame.
            var want = me - line * 1.35f - side * 0.62f;
            var lookAt = Vector3.Lerp(other, me, 0.35f);

            // Never inside a wall.
            var ray = want - me;
            float len = ray.magnitude;
            if (len > 0.05f)
            {
                var hits = Physics.RaycastAll(me, ray / len, len, ~0, QueryTriggerInteraction.Ignore);
                float nearest = len;
                for (int i = 0; i < hits.Length; i++)
                {
                    if (hits[i].collider == null) continue;
                    if (hits[i].collider.transform.IsChildOf(transform)) continue;
                    if (hits[i].distance < nearest) nearest = hits[i].distance;
                }
                if (nearest < len - 0.01f) want = me + ray / len * Mathf.Max(0.35f, nearest - 0.2f);
            }

            // Handheld: two slow sines at different rates. Never enough to notice as movement,
            // enough that the frame is not a still.
            _handheld += Time.unscaledDeltaTime;
            var drift = new Vector3(Mathf.Sin(_handheld * 0.61f) * 0.012f, Mathf.Sin(_handheld * 0.43f) * 0.009f, 0f);

            _camPos = _camInit ? Vector3.Lerp(_camPos, want, 4.5f * Time.unscaledDeltaTime) : want;
            _camInit = true;
            Cam.transform.position = _camPos + drift;

            var look = lookAt - Cam.transform.position;
            if (look.sqrMagnitude > 0.001f)
                Cam.transform.rotation = Quaternion.Slerp(
                    Cam.transform.rotation,
                    Quaternion.LookRotation(look) * Quaternion.Euler(drift.y * 40f, drift.x * 40f, 0f),
                    6f * Time.unscaledDeltaTime);
        }

        // Used by the cast sheet: park the camera where it is wanted and leave it there.
        public void FreezeCamera(Vector3 pos, Vector3 lookAt, float fov)
        {
            PhotoMode = true;
            FreeCamera = true;
            FreePos = pos;
            var dir = (lookAt - pos).normalized;
            _freeYaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            _freePitch = -Mathf.Asin(Mathf.Clamp(dir.y, -1f, 1f)) * Mathf.Rad2Deg;
            PhotoFov = fov;
            if (Cam != null)
            {
                Cam.transform.position = pos;
                Cam.transform.rotation = Quaternion.LookRotation(dir);
                Cam.fieldOfView = fov;
            }
        }

        public void EnterPhotoMode()
        {
            PhotoMode = true;
            PhotoYaw = Yaw;
            PhotoPitch = Pitch;
            PhotoDist = Dist;
            PhotoFov = 60f;
            FreePos = Cam.transform.position;
            _freeYaw = Yaw;
            _freePitch = Pitch;
        }

        public void ExitPhotoMode()
        {
            PhotoMode = false;
            FreeCamera = false;
            Cam.fieldOfView = 55f;
        }
    }
}
