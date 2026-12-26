using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;
using KModkit;
using Rnd = UnityEngine.Random;

public class PatternTile : MonoBehaviour
{
    [SerializeField] private leavingPatterns Module;
    [SerializeField] public KMSelectable Selectable;
    [SerializeField] public SpriteRenderer SpriteRenderer;
    [SerializeField] private Sprite[] TileSprites;

    public int spriteNum = 1;
    public int rotationNum = 0;

    int queuedRotations = 0;
    public bool rotating;

    public bool ModuleSolved;

    void Awake()
    {
        Selectable.OnInteract += delegate () { TilePress(); return false; };
        SetTile(Rnd.Range(1, 10), Rnd.Range(0, 4));
    }

    void TilePress()
    {
        if (ModuleSolved) return;
        queuedRotations += 1;
        Module.PlaySoundAtTile(transform);
        if (!rotating) StartCoroutine(Rotate());
    }

    public void SetTile(int sprite, int rotation)
    {
        spriteNum = sprite;
        SpriteRenderer.sprite = TileSprites[sprite - 1];
        rotationNum = rotation;
        transform.localRotation = Quaternion.Euler(90, 0, -rotation * 90);
    }

    IEnumerator Rotate()
    {
        rotating = true;
        while (queuedRotations > 0)
        {
            rotationNum++;
            rotationNum %= 4;
            Module.CheckSolution();
            Quaternion start = transform.localRotation;
            Quaternion target = start * Quaternion.AngleAxis(90f, new Vector3(0, 0, -1).normalized);
            float elapsed = 0f;
            while (elapsed < 1/8f)
            {
                elapsed += Time.deltaTime;
                transform.localRotation = Quaternion.Lerp(start, target, elapsed * 8);
                yield return null;
            }
            queuedRotations--;
        }
        rotating = false;
    }
}
