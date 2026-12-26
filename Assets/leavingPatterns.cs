using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;
using KModkit;
using Rnd = UnityEngine.Random;

public class leavingPatterns : MonoBehaviour
{
    [SerializeField] private KMBombInfo Bomb;
    [SerializeField] private KMAudio Audio;

    [SerializeField] private PatternTile[] Tiles;
    [SerializeField] private KMSelectable[] ArrowButtons;
    [SerializeField] private KMSelectable ResetButton;
    [SerializeField] private SpriteRenderer SolveMessage;
    [SerializeField] private Sprite[] SolveMessageSprites;
    [SerializeField] private AudioClip ArrowPressClip;
    [SerializeField] private AudioClip TileTurnClip;
    [SerializeField] private AudioClip SuccessClip;
    [SerializeField] private AudioClip SolveClip;

    int[][] PatternGraphPatternsInit = new int[][]
    {
        new int[] { 2, 3, 5, 7 }, // Top-Left (0)
        new int[] { 1, 8, 2, 5 }, // Top-Right (1)
        new int[] { 3, 5, 6, 4 }, // Top-Middle (2)
        new int[] { 8, 7, 3, 2 }, // Middle-Left (3)
        new int[] { 9, 9, 9, 9 }, // Center (4)
        new int[] { 7, 6, 1, 8 }, // Middle-Right (5)
        new int[] { 4, 1, 8, 6 }, // Bottom-Middle (6)
        new int[] { 6, 4, 7, 1 }, // Bottom-Left (7)
        new int[] { 5, 2, 4, 3 }  // Bottom-Right (8)
    };
    int[][] PatternGraphPatterns;
    int[][] PatternGraphRotations = new int[][]
    {
        new int[4],
        new int[4],
        new int[4],
        new int[4],
        new int[4],
        new int[4],
        new int[4],
        new int[4],
        new int[4]
    };
    int[][] PatternGraphConnections = new int[][]
    {
        new int[] { 1, 2, 3, 7 }, // Top-Left (0)
        new int[] { 0, 2, 5, 8 }, // Top-Right (1)
        new int[] { 0, 1, 3, 4 }, // Top-Middle (2)
        new int[] { 0, 2, 4, 7 }, // Middle-Left (3)
        new int[] { 2, 3, 5, 6 }, // Center (4)
        new int[] { 1, 4, 6, 8 }, // Middle-Right (5)
        new int[] { 4, 5, 7, 8 }, // Bottom-Middle (6)
        new int[] { 0, 3, 6, 8 }, // Bottom-Left (7)
        new int[] { 1, 5, 6, 7 }  // Bottom-Right (8)
    };
    int[][] PatternGraphLabels = new int[][]
    {
        new int[] { 0, 1, 2, 3 },
        new int[] { 0, 1, 2, 3 },
        new int[] { 0, 1, 2, 3 },
        new int[] { 0, 1, 2, 3 },
        new int[] { 0, 1, 2, 3 },
        new int[] { 0, 1, 2, 3 },
        new int[] { 0, 1, 2, 3 },
        new int[] { 0, 1, 2, 3 },
        new int[] { 0, 1, 2, 3 } 
    };
    int[][] TargetPatternRotations = new int[][]
    {
        new int[] { 1, 0, 3, 2 }, // 1
        new int[] { 2, 0, 1, 3 }, // 2
        new int[] { 3, 1, 0, 2 }, // 3
        new int[] { 0, 1, 3, 2 }, // 4
        new int[] { 0, 1, 3, 2 }, // 5
        new int[] { 2, 3, 1, 0 }, // 6
        new int[] { 2, 3, 1, 0 }, // 7
        new int[] { 0, 1, 3, 2 }, // 8
        new int[] { 1, 2, 0, 3 }  // 9
    };
    string[] PositionNames = { "Top-Left", "Top-Right", "Top-Middle", "Middle-Left", "Center", "Middle-Right", "Bottom-Middle", "Bottom-Left", "Bottom-Right" };
    string[] TilePositionNames = { "Top-Left", "Top-Right", "Bottom-Left", "Bottom-Right" };
    string[] ButtonNames = { "Top", "Left", "Right", "Bottom" };

    int[] referredPositions = { 0, 1, 2, 3 };
    int targetTile;
    int[] targetRotations;
    int currentPosition;

    int attempt;
    bool movedAfterReset;
    bool resetPressedOnce;
    bool[] buttonAnimating = new bool[5];

    static int ModuleIdCounter = 1;
    int ModuleId;
    private bool ModuleSolved;

    void Awake()
    {
        ModuleId = ModuleIdCounter++;
        for (int i = 0; i < 4; i++)
        {
            int a = i;
            ArrowButtons[a].OnInteract += delegate () { ArrowPress(a); return false; };
        }
        ResetButton.OnInteract += delegate () { ResetPress(); return false; };
    }

    void Start()
    {
        Log("On the Subject of Logging Notation: " +
            "Tiles are written in the format of \"(T#,#)\", where the first # is the tile pattern number (1-9, left-to-right in the manual's Page 1 table), and the second # is the rotation number (0-3); " +
            "Patterns in the Pattern Graph, in reading order, are referred to by the following position names: Top-Left, Top-Right, Top-Middle, Middle-Left, Center, Middle-Right, Bottom-Middle, Bottom-Left, Bottom-Right; " +
            "Patterns are simply written as a list of four tiles, in reading order of the pattern.");
        Generate();
    }

    void Generate()
    {
        attempt++;
        movedAfterReset = false;

        PatternGraphPatterns = PatternGraphPatternsInit.Select(x => x.Select(y => y).ToArray()).ToArray();
        for (int i = 0; i < 9; i++)
        {
            PatternGraphRotations[i] = new int[] { Rnd.Range(0, 4), Rnd.Range(0, 4), Rnd.Range(0, 4), Rnd.Range(0, 4) };
            PatternGraphLabels[i].Shuffle();
        }
        Log($"Attempt #{attempt}:");
        Log($"Generated Pattern Graph:");
        for (int i = 0; i < 9; i++)
        {
            Log($"{PositionNames[i]}: {LogPattern(i)}.");
        }
        Log($"Arrow Labels:");
        for (int i = 0; i < 9; i++)
        {
            Log($"{PositionNames[i]}: {Enumerable.Range(0, 4).Select(x => $"\"{PatternGraphLabels[i][x]}\" to {PositionNames[PatternGraphConnections[i][x]]}").Join(", ")}.");
        }

        referredPositions.Shuffle();
        Log($"Buttons' Referred Positions: {Enumerable.Range(0, 4).Select(x => $"{ButtonNames[x]} - {TilePositionNames[referredPositions[x]]}").Join(", ")}.");

        currentPosition = new int[] { 0, 1, 2, 3, 5, 6, 7, 8 }.PickRandom();
        Log($"Starting Position: {PositionNames[currentPosition]}.");

        targetTile = PatternGraphPatterns[currentPosition][0];
        targetRotations = TargetPatternRotations[targetTile - 1];
        Log($"Target Pattern: {Enumerable.Range(0, 4).Select(x => $"(T{targetTile},{targetRotations[x]})").Join(", ")}.");

        SetPattern();
    }

    void SetPattern()
    {
        for (int i = 0; i < 4; i++)
        {
            Tiles[i].SetTile(PatternGraphPatterns[currentPosition][i], PatternGraphRotations[currentPosition][i]);
        }
    }

    public void PlaySoundAtTile(Transform tile)
    {
        Audio.PlaySoundAtTransform(TileTurnClip.name, tile);
    }

    void ArrowPress(int a)
    {
        if (Tiles.Any(x => x.rotating)) return;
        Audio.PlaySoundAtTransform(ArrowPressClip.name, ArrowButtons[a].transform);
        ArrowButtons[a].AddInteractionPunch();
        if (!buttonAnimating[a]) StartCoroutine(ButtonAnim(a, 0.0015f));

        if (ModuleSolved) return;
        if (!movedAfterReset)
        {
            Log($"User Interactions:");
            movedAfterReset = true;
        }
        resetPressedOnce = false;

        PatternGraphRotations[currentPosition] = Enumerable.Range(0, 4).Select(x => Tiles[x].rotationNum).ToArray();
        Log($"Pressed the {ButtonNames[a]} arrow button with the {PositionNames[currentPosition]} pattern being {LogPattern(currentPosition)}:");

        int referredPosition = referredPositions[a];
        int referredTileRotation = Tiles[referredPosition].rotationNum;
        int newPosition = PatternGraphConnections[currentPosition][PatternGraphLabels[currentPosition].IndexOf(x => x == referredTileRotation)];

        int temp = PatternGraphPatterns[currentPosition][referredPosition];
        PatternGraphPatterns[currentPosition][referredPosition] = PatternGraphPatterns[newPosition][referredPosition];
        PatternGraphPatterns[newPosition][referredPosition] = temp;

        int temp2 = PatternGraphRotations[currentPosition][referredPosition];
        PatternGraphRotations[currentPosition][referredPosition] = PatternGraphRotations[newPosition][referredPosition];
        PatternGraphRotations[newPosition][referredPosition] = temp2;

        Log($"The Tile in the referred position ({TilePositionNames[referredPositions[a]]}) has a rotation number of {referredTileRotation}.");
        Log($"Following the arrow labeled with \"{referredTileRotation}\" from {PositionNames[currentPosition]}. New position - {PositionNames[newPosition]}.");
        Log($"The {PositionNames[currentPosition]} pattern is now {LogPattern(currentPosition)}. The {PositionNames[newPosition]} pattern is now {LogPattern(newPosition)}.");

        currentPosition = newPosition;
        SetPattern();
        CheckSolution();
    }

    void ResetPress()
    {
        if (!movedAfterReset) return;
        Audio.PlaySoundAtTransform(ArrowPressClip.name, ResetButton.transform);
        ResetButton.AddInteractionPunch();
        if (!buttonAnimating[4]) StartCoroutine(ButtonAnim(4, 0.02142f));

        if (ModuleSolved) return;
        if (resetPressedOnce)
        {
            Log("Module has been reset...");
            Generate();
        }
        else resetPressedOnce = true;
    }

    public void CheckSolution()
    {
        if (currentPosition != 4) return;
        bool correct = true;
        for (int i = 0; i < 4; i++)
        {
            if (Tiles[i].spriteNum != targetTile || Tiles[i].rotationNum != targetRotations[i])
            {
                correct = false;
                break;
            }
        }
        if (correct) Solve();
    }

    void Solve()
    {
        Log($"The Center pattern has been set to the Target Pattern. Module solved!");
        ModuleSolved = true;
        for (int t = 0; t < 4; t++) Tiles[t].ModuleSolved = true;
        StartCoroutine(SolveAnim());
    }

    IEnumerator ButtonAnim(int buttonIdx, float startY)
    {
        GameObject button = buttonIdx == 4 ? ResetButton.gameObject : ArrowButtons[buttonIdx].gameObject;
        buttonAnimating[buttonIdx] = true;
        Vector3 start = new Vector3(button.transform.localPosition.x, startY, button.transform.localPosition.z);
        Vector3 end = start - new Vector3(0, 0.005f, 0);
        for (float t = 0; t < 0.1f; t += Time.deltaTime)
        {
            button.transform.localPosition = Vector3.Lerp(start, end, (float)Math.Cos(Math.PI * (5f * t - 0.5f)));
            yield return null;
        }
        for (float t = 0; t < 0.1f; t += Time.deltaTime)
        {
            button.transform.localPosition = Vector3.Lerp(end, start, (float)Math.Cos(Math.PI * (5f * t - 0.5f)));
            yield return null;
        }
        button.transform.localPosition = start;
        buttonAnimating[buttonIdx] = false;
    }

    IEnumerator SolveAnim()
    {
        Audio.PlaySoundAtTransform(SuccessClip.name, transform);
        yield return new WaitForSeconds(1f);
        for (float t = 0; t < 2f; t += Time.deltaTime)
        {
            for (int i = 0; i < 4; i++)
            {
                Tiles[i].SpriteRenderer.color = Color.Lerp(Color.white, Color.black, 0.5f * t);
            }
            yield return null;
        }
        Audio.PlaySoundAtTransform(SolveClip.name, transform);
        for (int i = 0; i < 3; i++)
        {
            SolveMessage.color = Color.black;
            SolveMessage.sprite = SolveMessageSprites[i];
            if (i == 2) GetComponent<KMBombModule>().HandlePass();
            for (float t = 0; t < 1f; t += Time.deltaTime)
            {
                SolveMessage.color = Color.Lerp(Color.black, Color.white, t);
                yield return null;
            }
            yield return new WaitForSeconds(4.516f);
            if (i != 2)
            {
                for (float t = 0; t < 1f; t += Time.deltaTime)
                {
                    SolveMessage.color = Color.Lerp(Color.white, Color.black, t);
                    yield return null;
                }
            }
        }
    }

    void Log(object arg)
    {
        Debug.Log($"[Leaving Patterns #{ModuleId}] {arg}");
    }

    string LogPattern(int p)
    {
        return $"{Enumerable.Range(0, 4).Select(x => $"(T{PatternGraphPatterns[p][x]},{PatternGraphRotations[p][x]})").Join(", ")}";
    }

#pragma warning disable 414
    private readonly string TwitchHelpMessage = @"Use <!{0} TL/TR/BL/BR (#)> to rotate the top-left/top-right/bottom-left/bottom-right tile (optionally, # times). Use <!{0} T/L/R/B (#)> to press the top/left/right/bottom arrow button (optionally, # times). These two types of commands can be chained using semicolons or spaces (e.g. <!{0} TR;TL 2;T 2;TR 3;R> or <!{0} TR TL 2 T 2 TR 3 R>). Use <!{0} reset> to press the reset button twice to reset the module.";
#pragma warning restore 414

    IEnumerator ProcessTwitchCommand(string Command)
    {
		var commandArgs = Command.ToUpperInvariant().Split(new[] { ";", " " }, StringSplitOptions.RemoveEmptyEntries);
        if (commandArgs[0] == "RESET" && commandArgs.Length == 1)
        {
            if (!movedAfterReset) yield return "sendtochaterror!h The module is currently unable to be reset!";
            else
            {
                yield return null;
                ResetButton.OnInteract();
                yield return new WaitForSeconds(0.075f);
                ResetButton.OnInteract();
                yield return new WaitForSeconds(0.075f);
            }
        }
        else
        {
            string[] buttonNames = { "TL", "TR", "BL", "BR", "T", "L", "R", "B" };
            string[] tileNames = { "TL", "TR", "BL", "BR" };
            string[] arrowNames = { "T", "L", "R", "B" };
            List<object> commands = new List<object>();
            foreach (var arg in commandArgs)
            {
                int repeats;
                if (buttonNames.Contains(arg)) commands.Add(arg);
                else if (int.TryParse(arg, out repeats))
                {
                    if (repeats >= 1)
                    {
                        if (!buttonNames.Contains(commands.Last())) yield return $"sendtochaterror!h Tried to specify a press count ({repeats}) for another press count ({commands.Last()})!";
                        else commands.Add(repeats);
                    }
                    else yield return $"sendtochaterror!h Invalid press count ({repeats}) detected!";

                }
                else yield return $"sendtochaterror!h Invalid command ({arg}) specified!";
            }

            yield return null;
            for (int i = 0; i < commands.Count(); i++)
            {
                string button = commands[i].ToString();
                int repeats;
                if (i < commands.Count() - 1)
                {
                    repeats = commands[i + 1] is int ? (int)commands[i + 1] : 1;
                    if (commands[i + 1] is int) i += 1;
                }
                else repeats = 1;
                
                if (tileNames.Contains(button))
                {
                    for (int r = 0; r < repeats; r++)
                    {
                        Tiles[tileNames.IndexOf(x => x == button)].Selectable.OnInteract();
                        if (ModuleSolved)
                        {
                            yield return "solve";
                            break;
                        }
                        yield return new WaitForSeconds(0.1f);
                    }
                }
                else
                {
                    for (int r = 0; r < repeats; r++)
                    {
                        while (Tiles.Any(x => x.rotating)) yield return null;
                        ArrowButtons[arrowNames.IndexOf(x => x == button)].OnInteract();
                        if (ModuleSolved)
                        {
                            yield return "solve";
                            break;
                        }
                        yield return new WaitForSeconds(0.1f);
                    }
                }
                if (ModuleSolved)
                {
                    yield return "solve";
                    break;
                }
                yield return new WaitForSeconds(0.1f);
            }
        }
    }

    /* 
     I'm too lazy to come up with a good solve alg that brings all the needed tiles to the center, so   here's a simple fake solve alg!:
     1. Teleport to the center;
     2. Override the pattern tiles with the required ones (all at rotation number 0 so that we are guaranteed to be required to rotate them);
     3. Orient them to make the target pattern;
     4. Profit! 
    */
    IEnumerator TwitchHandleForcedSolve()
    {
        currentPosition = 4;
        for (int i = 0; i < 4; i++)
        {
            PatternGraphPatterns[currentPosition][i] = targetTile;
            PatternGraphRotations[currentPosition][i] = 0;
        }
        yield return null;
        SetPattern();
        for (int t = 0; t < 4; t++)
        {
            while (Tiles[t].rotationNum != targetRotations[t])
            {
                Tiles[t].Selectable.OnInteract();
                yield return new WaitForSeconds(0.1f);
            }
        }
    }
}
