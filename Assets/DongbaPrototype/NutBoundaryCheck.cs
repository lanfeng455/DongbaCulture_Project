#if UNITY_EDITOR || UNITY_STANDALONE
using System;
using System.Collections;
using System.IO;
using System.Reflection;
using Ivan.Diorama;
using Ivan.Puzzle;
using Ivan.Scroll;
using UnityEngine;

namespace DongbaPrototype
{
    // Launch a desktop player with --nut-boundary-check. Only the setups move
    // bodies directly. The pushes use the real controller and collision solver.
    public sealed class NutBoundaryCheck : MonoBehaviour
    {
        const string Folder = "Verification/nut-boundary";
        int failures;
        int frame;
        bool capture;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "--nut-boundary-check") < 0) return;
            var host = new GameObject("Nut boundary verification");
            DontDestroyOnLoad(host);
            host.AddComponent<NutBoundaryCheck>();
        }

        static T Field<T>(object obj, string name) => (T)obj.GetType()
            .GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).GetValue(obj);

        void Check(bool passed, string label)
        {
            if (!passed) failures++;
            string line = (passed ? "PASS " : "FAIL ") + label;
            File.AppendAllText(Folder + "/checks.txt", line + "\n");
            Debug.Log("[NutBoundaryCheck] " + line);
        }

        static void Place(Rigidbody body, Vector3 position)
        {
            body.linearVelocity = Vector3.zero;
            body.position = position;
            body.transform.position = position;
            Physics.SyncTransforms();
        }

        static IEnumerator WalkTo(DioramaPlayerController player, Rigidbody actor, float x, float z)
        {
            float deadline = Time.time + 1.8f;
            while (Time.time < deadline)
            {
                Vector2 delta = new Vector2(x-actor.position.x,z-actor.position.z);
                if (delta.magnitude < .045f) break;
                player.SetAutoMoveInput(delta.normalized, Mathf.Min(3.6f,delta.magnitude*10));
                yield return null;
            }
            player.SetAutoMoveInput(Vector2.zero);
        }

        IEnumerator Frames()
        {
            while (true)
            {
                yield return new WaitForEndOfFrame();
                if (!capture) continue;
                var image = ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes($"{Folder}/frame-{frame++:D4}.jpg", image.EncodeToJPG(90));
                Destroy(image);
            }
        }

        IEnumerator Start()
        {
            Directory.CreateDirectory(Folder);
            File.WriteAllText(Folder + "/checks.txt", "");
            float deadline = Time.realtimeSinceStartup + 45;
            while (!FindFirstObjectByType<ObliqueForest>() && Time.realtimeSinceStartup < deadline) yield return null;
            var forest = FindFirstObjectByType<ObliqueForest>();
            if (!forest) { Check(false,"Forest boot"); Application.Quit(1); yield break; }
            yield return null;
            yield return forest.ResumeStoryChapter(3);
            var puzzle = FindFirstObjectByType<Beat4Puzzle>();
            var player = FindFirstObjectByType<DioramaPlayerController>();
            Check(puzzle && player, "Loaded bear and boar");
            if (!puzzle || !player) { Application.Quit(1); yield break; }
            FindFirstObjectByType<ScrollPlayDirector>()?.SetMode(ScrollPlayDirector.PlayMode.Manual);
            foreach (var trip in FindObjectsByType<StoryTripwire>(FindObjectsSortMode.None)) trip.enabled = false;
            player.SetStageMovementLock(false);
            var actor = player.GetComponent<Rigidbody>();
            var wall = Field<BoxCollider>(puzzle, "m_airWall");
            var nut = Field<Beat4TriggerZone>(puzzle, "m_nutZone").GetComponent<SphereCollider>();
            Place(actor, new Vector3(69,0,-4));
            Place(Field<Transform>(puzzle,"m_axe").GetComponent<Rigidbody>(), nut.transform.TransformPoint(nut.center));
            yield return new WaitForSeconds(3);
            DialogueDisplay.Instance?.HideDialogue();
            Check(puzzle.NutHalfCount == 2, "Real split");
            if (puzzle.NutHalfCount != 2) { Application.Quit(1); yield break; }

            var beasts = Field<IList>(puzzle,"m_beasts");
            var boar = Field<Beat4TriggerZone>(beasts[0],"Zone").GetComponent<SphereCollider>();
            var first = puzzle.NutHalfPushFeedback(0).GetComponent<Rigidbody>();
            var body = puzzle.NutHalfPushFeedback(1).GetComponent<Rigidbody>();
            var shape = body.GetComponent<DioramaObstacle>().Collider;
            Place(body, new Vector3(69,body.position.y,-4));
            Place(first, boar.transform.TransformPoint(boar.center));
            yield return new WaitForSeconds(3);
            DialogueDisplay.Instance?.HideDialogue();
            Check(puzzle.FedBeastCount == 1 && wall.enabled, "One delivered, passage closed");
            Check(!Physics.GetIgnoreCollision(shape,wall), "Physical wall collision retained");
            Place(body, new Vector3(wall.bounds.max.x+1,body.position.y,-4));
            yield return new WaitForSeconds(.12f);
            Check(shape.bounds.max.x < wall.bounds.min.x, "Already escaped half recovered");

            // Stress the two long sides away from both delivery zones.
            foreach (var side in new[] { -1, 1 })
            {
                Place(body,new Vector3(68,body.position.y,side*7));
                body.linearVelocity = Vector3.forward * (side*32);
                yield return new WaitForSeconds(.6f);
                // The south wall is rotated. Measure along its normal at the
                // actual contact point rather than using the centreline's Z.
                var boundary = GameObject.Find("Puzzle 1 碰撞体 ("+(side<0 ? 3 : 4)+")").GetComponent<BoxCollider>();
                Vector3 point = shape.bounds.center;
                point.y = boundary.bounds.center.y;
                float sideGap = Vector3.Distance(point,boundary.ClosestPoint(point)) - shape.bounds.extents.x;
                Check(sideGap>player.GetComponent<CapsuleCollider>().bounds.size.x && sideGap<1.3f,
                    "Side stop leaves a walkable gap: "+sideGap);
            }

            Time.captureFramerate = 30;
            StartCoroutine(Frames());
            Place(body,new Vector3(75,body.position.y,-4));
            Place(actor,new Vector3(shape.bounds.min.x-.42f,0,shape.bounds.center.z));
            yield return new WaitForSeconds(1);
            capture = true;
            yield return new WaitForSeconds(.35f);
            player.SetAutoMoveInput(Vector2.right,4);
            yield return new WaitForSeconds(2);
            player.SetAutoMoveInput(Vector2.zero);
            float edge = shape.bounds.max.x;
            float gap = wall.bounds.min.x-edge;
            Check(edge>76.9f && gap>player.GetComponent<CapsuleCollider>().bounds.size.x, "Push reaches stop with a return lane, edge="+edge+", gap="+gap);
            yield return new WaitForSeconds(.35f);
            Bounds stop = shape.bounds;
            float lane = edge + gap*.5f;
            yield return WalkTo(player,actor,stop.min.x-.34f,stop.max.z+.42f);
            yield return WalkTo(player,actor,lane,stop.max.z+.42f);
            yield return WalkTo(player,actor,lane,stop.center.z);
            Check(actor.position.x>edge && Mathf.Abs(actor.position.z-stop.center.z)<.15f,
                "Walked around the fruit into the gap at "+actor.position);
            player.SetAutoMoveInput(Vector2.left,4);
            yield return new WaitForSeconds(1.4f);
            player.SetAutoMoveInput(Vector2.zero);
            Check(shape.bounds.max.x < edge-.6f, "Player pushes the same half back to "+shape.bounds.max.x);
            capture = false;

            Debug.Log("[NutBoundaryCheck] Delivery clip begins at frame "+frame);
            Place(body,new Vector3(74,body.position.y,6.9f));
            Place(actor,new Vector3(shape.bounds.min.x-.42f,0,shape.bounds.center.z));
            yield return new WaitForSeconds(.8f);
            capture = true;
            yield return new WaitForSeconds(.35f);
            player.SetAutoMoveInput(Vector2.right,4);
            for (int i=0;i<120 && puzzle.FedBeastCount<2;i++) yield return null;
            player.ClearAutoMoveInput();
            yield return new WaitForSeconds(.3f);
            DialogueDisplay.Instance?.CompleteCurrentLine();
            yield return new WaitForSeconds(1.4f);
            capture = false;
            DialogueDisplay.Instance?.HideDialogue();
            yield return new WaitForSeconds(5);
            Check(puzzle.FedBeastCount==2 && puzzle.IsSolved && !wall.enabled, "Second delivery opens the exit");
            File.WriteAllText(Folder+"/frame-count.txt",frame.ToString());
            Time.captureFramerate = 0;
            Application.Quit(failures==0?0:1);
        }
    }
}
#endif
