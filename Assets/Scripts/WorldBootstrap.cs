using UnityEngine;

namespace Fransawi
{
    // The street is assembled from code at runtime, so the repo holds no scene content:
    // one empty scene + this bootstrap is the whole world for now.
    public static class WorldBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.1f;
            sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            RenderSettings.ambientLight = new Color(0.55f, 0.58f, 0.62f);

            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.localScale = new Vector3(20f, 1f, 20f);

            var road = GameObject.CreatePrimitive(PrimitiveType.Cube);
            road.name = "Road";
            road.transform.position = new Vector3(0f, 0.02f, 0f);
            road.transform.localScale = new Vector3(8f, 0.04f, 120f);
            road.GetComponent<Renderer>().material.color = new Color(0.15f, 0.15f, 0.16f);

            for (int i = 0; i < 8; i++)
            {
                float z = -50f + i * 14f;
                for (int side = -1; side <= 1; side += 2)
                {
                    var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    b.name = $"Block_{i}_{side}";
                    float h = Random.Range(6f, 14f);
                    b.transform.position = new Vector3(side * 9f, h / 2f, z);
                    b.transform.localScale = new Vector3(6f, h, 10f);
                    b.GetComponent<Renderer>().material.color = new Color(Random.value * 0.4f + 0.3f, 0.3f, 0.28f);
                }
            }

            var player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            player.name = "Player";
            player.transform.position = new Vector3(0f, 1f, -20f);
            player.AddComponent<CharacterController>();
            var playerCam = player.AddComponent<Camera>();
            playerCam.transform.localPosition = new Vector3(0f, 1.6f, -4f);
            playerCam.transform.localRotation = Quaternion.Euler(10f, 0f, 0f);

            var hud = new GameObject("HUD").AddComponent<Hud>();
            Object.DontDestroyOnLoad(hud.gameObject);
        }
    }

    public class Hud : MonoBehaviour
    {
        void OnGUI()
        {
            var style = new GUIStyle(GUI.skin.label) { fontSize = 34 };
            GUI.Label(new Rect(24, 20, 900, 60), "FRANSAWI - boot OK", style);
            GUI.Label(new Rect(24, 70, 900, 60), "Unity CI test build", style);
        }
    }
}
