using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.Rendering;

// Applies quality to actual scene renderers and particle systems, not just the menu label.
// Persisted across scene loads so newly instantiated track segments also receive settings.
public sealed class GraphicsPresetRuntime : MonoBehaviour
{
	private sealed class RendererSettings
	{
		public ShadowCastingMode shadowCastingMode;
		public bool receiveShadows;
		public bool isTrainRenderer;
	}

	private sealed class ParticleSettings
	{
		public float rateOverTime;
	}

	// Weak keys keep destroyed scene objects from accumulating in static caches.
	private static readonly ConditionalWeakTable<Renderer, RendererSettings> originalRendererSettings =
		new ConditionalWeakTable<Renderer, RendererSettings>();
	private static readonly ConditionalWeakTable<ParticleSystem, ParticleSettings> originalParticleSettings =
		new ConditionalWeakTable<ParticleSystem, ParticleSettings>();
	private static Shader trainLitShader;

	private void OnEnable()
	{
		UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
	}

	private void OnDisable()
	{
		UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
	}

	private void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
	{
		CustomGameSettings.ReapplyGraphicsToScene();
	}

	public static void ApplySceneObjects(int quality)
	{
		ApplyRenderers(Object.FindObjectsOfType<Renderer>(), quality);
		ApplyParticles(Object.FindObjectsOfType<ParticleSystem>(), quality);
	}

	// Track chunks are pooled and activated throughout a run. Apply settings to a
	// single chunk as it is placed instead of periodically rescanning the scene.
	public static void ApplyHierarchy(GameObject root, int quality)
	{
		if (root == null) return;
		ApplyRenderers(root.GetComponentsInChildren<Renderer>(true), quality);
		ApplyParticles(root.GetComponentsInChildren<ParticleSystem>(true), quality);
		ApplyLights(root.GetComponentsInChildren<Light>(true), quality);
	}

	private static void ApplyLights(Light[] lights, int quality)
	{
		for (int i = 0; i < lights.Length; i++)
		{
			Light light = lights[i];
			if (light == null) continue;
			light.shadows = quality >= 2 ? LightShadows.None : quality == 1 ? LightShadows.Hard : LightShadows.Soft;
		}
	}

	private static void ApplyRenderers(Renderer[] renderers, int quality)
	{
		for (int i = 0; i < renderers.Length; i++)
		{
			Renderer r = renderers[i];
			if (r == null || r.GetComponentInParent<UIWidget>() != null) continue;
			RendererSettings original;
			if (!originalRendererSettings.TryGetValue(r, out original))
			{
				original = new RendererSettings
				{
					shadowCastingMode = r.shadowCastingMode,
					receiveShadows = r.receiveShadows,
					isTrainRenderer = UsesTrainLitMaterial(r)
				};
				originalRendererSettings.Add(r, original);
			}
			if (quality >= 2)
			{
				r.shadowCastingMode = ShadowCastingMode.Off;
				r.receiveShadows = false;
			}
			else if (original.isTrainRenderer)
			{
				// The original train renderers ship with cast/receive disabled.
				// Enable them only in High/Ultra; keep other legacy renderers untouched.
				r.shadowCastingMode = ShadowCastingMode.On;
				r.receiveShadows = true;
			}
			else
			{
				r.shadowCastingMode = original.shadowCastingMode;
				r.receiveShadows = original.receiveShadows;
			}
		}
	}

	private static bool UsesTrainLitMaterial(Renderer renderer)
	{
		if (trainLitShader == null) trainLitShader = Shader.Find("Subway/Train Mobile Lit");
		if (trainLitShader == null) return false;

		Material[] materials = renderer.sharedMaterials;
		for (int i = 0; i < materials.Length; i++)
			if (materials[i] != null && materials[i].shader == trainLitShader) return true;
		return false;
	}

	private static void ApplyParticles(ParticleSystem[] particles, int quality)
	{
		for (int i = 0; i < particles.Length; i++)
		{
			ParticleSystem ps = particles[i];
			if (ps == null || ps.GetComponentInParent<UIWidget>() != null) continue;
			var emission = ps.emission;
			ParticleSettings original;
			if (!originalParticleSettings.TryGetValue(ps, out original))
			{
				original = new ParticleSettings { rateOverTime = emission.rateOverTimeMultiplier };
				originalParticleSettings.Add(ps, original);
			}
			emission.rateOverTimeMultiplier = original.rateOverTime *
				(quality == 0 ? 1.25f : quality == 1 ? 1f : quality == 2 ? 0.45f : 0.1f);
		}
	}
}
