using System;
using System.Collections.Generic;
using UnityEngine;

public class CharacterModelPreviewFactory : MonoBehaviour
{
	[Serializable]
	private class CharacterModelSetup
	{
		public string name;

		public Material material;

		public Mesh mesh;

		public AnimationClip animationClip;

		public AnimationClip headRotationAnimationClip;
	}

	[SerializeField]
	private GameObject characterModelPreviewPrefab;

	[SerializeField]
	private CharacterModelSetup[] characters;

	private Dictionary<string, CharacterModelSetup> name2character = new Dictionary<string, CharacterModelSetup>();

	private static CharacterModelPreviewFactory instance;

	public static CharacterModelPreviewFactory Instance
	{
		get
		{
			return instance ?? (instance = UnityEngine.Object.FindObjectOfType(typeof(CharacterModelPreviewFactory)) as CharacterModelPreviewFactory);
		}
	}

	public void Awake()
	{
		CharacterModelSetup[] array = characters ?? new CharacterModelSetup[0];
		foreach (CharacterModelSetup characterModelSetup in array)
		{
			if (characterModelSetup != null && !string.IsNullOrEmpty(characterModelSetup.name))
				name2character[characterModelSetup.name] = characterModelSetup;
		}
	}

	public bool HasPreview(string name)
	{
		CharacterModelSetup setup;
		return characterModelPreviewPrefab != null && name2character.TryGetValue(name, out setup) && setup.mesh != null && setup.material != null;
	}

	public GameObject GetCharacterModelPreview(string name)
	{
		CharacterModelSetup value;
		if (HasPreview(name) && name2character.TryGetValue(name, out value))
		{
			GameObject gameObject = UnityEngine.Object.Instantiate(characterModelPreviewPrefab) as GameObject;
			SkinnedMeshRenderer componentInChildren = gameObject.GetComponentInChildren<SkinnedMeshRenderer>(true);
			if (componentInChildren == null) { Destroy(gameObject); return null; }
			componentInChildren.sharedMaterial = value.material;
			componentInChildren.sharedMesh = value.mesh;
			Animation component = gameObject.GetComponent<Animation>();
			if (component == null) return gameObject;
			if (value.animationClip != null)
			{
			component.AddClip(value.animationClip, "clip");
			component.Play("clip");
			component["clip"].speed = 0f;
			}
			if (value.headRotationAnimationClip != null)
			{
			component.AddClip(value.headRotationAnimationClip, "headClip");
			component["headClip"].blendMode = AnimationBlendMode.Blend;
			component["headClip"].weight = 1f;
			component["headClip"].layer = 10;
			component["headClip"].enabled = true;
			component["headClip"].speed = 0f;
			component["headClip"].normalizedTime = 0f;
			}
			return gameObject;
		}
		Debug.LogError("could not find preview character model for '" + name + "'.");
		return null;
	}

	public void Start()
	{
	}
}
