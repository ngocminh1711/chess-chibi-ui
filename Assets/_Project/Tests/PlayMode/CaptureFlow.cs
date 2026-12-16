using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using ChibiRealms.App;
using ChibiRealms.Domain;
using ChibiRealms.Presentation.Combat;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ChibiRealms.Tests
{
    public class CaptureFlow
    {
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        private static FieldInfo Field(string name) => typeof(MatchScreen).GetField(name, Private);
        private static void Invoke(MatchScreen screen, string name, params object[] args)
            => typeof(MatchScreen).GetMethod(name, Private).Invoke(screen, args);

        [UnityTest]
        public IEnumerator TC_FEAT_006_US1_01_OfflineCapturePlaysAndSkips()
        {
            const string saveKey = "casual.offline.v1";
            bool hadSave = PlayerPrefs.HasKey(saveKey);
            string saved = PlayerPrefs.GetString(saveKey, "");
            try
            {
                yield return SceneManager.LoadSceneAsync("Casual");
                var screen = UnityEngine.Object.FindFirstObjectByType<MatchScreen>();
                Assert.IsNotNull(screen, "MatchScreen must exist in the game scene");
                Field("computer").SetValue(screen, false);
                Field("eastern").SetValue(screen, false);
                Invoke(screen, "NewBoard");
                var board = (Board)Field("board").GetValue(screen);
                var scene = new BoardSceneRenderer();
                Field("boardScene").SetValue(screen, scene);
                scene.Sync(board, false, -1, new HashSet<int>());

                void Tap(int file, int rank) => Invoke(screen, "Tap", file, rank);
                Tap(4, 1); Tap(4, 3); // e2-e4
                Tap(3, 6); Tap(3, 4); // d7-d5
                Assert.IsFalse(scene.IsCapturePlaying, "Quiet moves must not play capture");
                Tap(4, 3); Tap(3, 4); // e4xd5
                Assert.AreEqual('P', board.At(3, 4));
                Assert.IsTrue(scene.IsCapturePlaying);
                Tap(3, 7); Tap(3, 4); // Qd8xd5
                Tap(4, 0); Tap(4, 1); // Ke1-e2
                Tap(3, 4); Tap(3, 2); // Qd5-d3+
                Tap(4, 1); Tap(3, 2); // Ke2xd3
                Assert.AreEqual('K', board.At(3, 2), "White king should capture the queen");
                scene.Sync(board, false, -1, new HashSet<int>());
                var animation = typeof(BoardSceneRenderer).GetField("capture", Private).GetValue(scene);
                Assert.IsNotNull(animation);
                var attacker = (GameObject)animation.GetType().GetField("attacker", Private).GetValue(animation);
                Assert.IsNotNull(attacker);
                Assert.Greater(attacker.GetComponentsInChildren<MeshFilter>().Length, 0);
                bool textured = false;
                var details = new System.Text.StringBuilder();
                var expectedMaterial = Resources.Load<Material>("Models/TripoSR/chess-white-king/king-white");
                var expectedModel = Resources.Load<GameObject>("Models/TripoSR/chess-white-king/mesh");
                details.Append("resource material=").Append(expectedMaterial).Append(", model=").Append(expectedModel);
                if (expectedMaterial != null) details.Append(", texture=").Append(expectedMaterial.mainTexture);
                foreach (var renderer in attacker.GetComponentsInChildren<Renderer>())
                {
                    details.Append("; renderer=").Append(renderer.name).Append(", material=").Append(renderer.sharedMaterial);
                    if (renderer.sharedMaterial != null && renderer.sharedMaterial == expectedMaterial)
                        textured = renderer.sharedMaterial.mainTexture != null;
                }
                Assert.IsTrue(textured, "White king must use the TripoSR textured material. " + details);
                scene.CancelCapture();
                Assert.IsFalse(scene.IsCapturePlaying);
                Assert.AreEqual('K', board.At(3, 2), "Skipping must preserve the committed board");
                yield return null;
            }
            finally
            {
                if (hadSave) PlayerPrefs.SetString(saveKey, saved);
                else PlayerPrefs.DeleteKey(saveKey);
                PlayerPrefs.Save();
            }
        }
    }
}
