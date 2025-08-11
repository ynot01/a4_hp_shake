using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using UnityEngine;
using HarmonyLib;
using Managers;
using Entities.Player;
using KinematicCharacterController.Examples;

namespace hp_shake
{
	class HP_Shake_Component : MonoBehaviour
	{
		static ExampleCharacterCamera active_camera;
		static float progress = 420f;
		static float scale = 1f;
		static float lastWrittenScale = -1f;
		static bool GUIShow = false;
		static readonly string Path = Application.persistentDataPath + "/hp_shake.cfg";
		void Awake() {
			try {
				scale = float.Parse(File.ReadAllText(Path));
				lastWrittenScale = scale;
			} catch {}
			Harmony.CreateAndPatchAll(typeof(HP_Shake_Component));
		}

		void OnGUI ()
		{
			if (GUIShow) {
				GUI.Box(new Rect(10,10,100,80), "HPShake Scale");
				scale = GUI.HorizontalSlider(new Rect(20,40,80,20), scale, 0f, 2f);
				GUI.TextArea(new Rect(20, 60, 80, 20), scale.ToString());
			}
		}

		void Update() {
			if (lastWrittenScale != scale) {
				try {
					lastWrittenScale = scale; // Even if it fails, set it, we don't want to i/o every frame
					File.WriteAllText(Path, scale.ToString());
				} catch {}
			}
			if(Input.GetKeyDown(KeyCode.F6)) {
				GUIShow = !GUIShow;
			}
			if (InputManager.LockState != InputManager.InputLockMode.Locked) { return; }
			if (!active_camera || !PlayerManager.LocalPlayerObject) { return; }
			PlayerManager.LocalPlayerObject.TryGetComponent(out PlayerHealth healthComponent);
			if (!healthComponent) { return; }
			float currentHP = healthComponent.CurrentValue;
			float maxHP = healthComponent.MaxValue;
			float inverse_hp_percent = Math.Abs((currentHP / maxHP) - 1f) * 5 * scale; // 0 at 100%hp, 4.95 at 1% hp
			Vector3 rotation = new(
				(Mathf.PerlinNoise(progress, 0) - 0.466666f + Mathf.PerlinNoise(progress/10f, 0) - 0.466666f) * inverse_hp_percent,
				(Mathf.PerlinNoise(0, progress) - 0.466666f + Mathf.PerlinNoise(0, progress/10f) - 0.466666f) * inverse_hp_percent,
				0
			);
			active_camera.UpdateWithInput(0, 0, rotation);
			progress += 0.01f;
		}

		[HarmonyPostfix]
		[HarmonyPatch(typeof(ExampleCharacterCamera), nameof(ExampleCharacterCamera.Awake))]
		static void OverrideAwake(ExampleCharacterCamera __instance) {
			if ((!active_camera || !active_camera.isActiveAndEnabled) && __instance.isActiveAndEnabled) {
				active_camera = __instance;
			}
		}
	}

	[BepInPlugin("hp_shake", "HP Shake", "0.0.2")]
	public class HP_Shake : BasePlugin
	{
		internal static new ManualLogSource Log;

		public override void Load()
		{
			Log = base.Log;

			AddComponent<HP_Shake_Component>();

			Log.LogInfo($"Plugin hp_shake loaded successfully.");
		}
	}
}