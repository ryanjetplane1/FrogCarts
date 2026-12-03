#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

// Exercises the real scene's pickup, inventory, riding, checkout, restart and failure states.
// It does not replace a human test of steering feel, jumping, or camera rendering.
public class FrogCartSmokeRunner : MonoBehaviour
{
    IEnumerator Start()
    {
        DontDestroyOnLoad(gameObject);
        IEnumerator steps = CheckRound();
        while (true)
        {
            bool next;
            object yielded = null;
            try
            {
                next = steps.MoveNext();
                if (next) yielded = steps.Current;
            }
            catch (Exception error)
            {
                Report(false, error.ToString());
                yield break;
            }
            if (!next) break;
            yield return yielded;
        }
        Report(true, "PASS checks: carry follows frog/cart; locked hands and scripted hang recovery; cargo, ride/exit, checkout, restart, pause, four wall dismounts, bounds recovery and loss.");
    }

    IEnumerator CheckRound()
    {
        for (int i = 0; i < 25; i++) yield return new WaitForFixedUpdate();
        ShoppingTrip trip = FindFirstObjectByType<ShoppingTrip>();
        Check(trip != null && !trip.Finished, "Round did not start.");
        Check(FindObjectsByType<ShoppingTrip>(FindObjectsSortMode.None).Length == 1, "Duplicate round managers.");
        Check(FindObjectsByType<Joint>(FindObjectsSortMode.None).Length == 0,
            "The scripted hang must not spawn physics joints.");
        ShopperPatrol[] humans = FindObjectsByType<ShopperPatrol>(FindObjectsSortMode.None);
        Check(humans.Length >= 10, "Human shoppers missing.");
        foreach (ShopperPatrol human in humans)
            Check(human.GetComponent<CapsuleCollider>().height > trip.frog.GetComponent<CapsuleCollider>().height * 6f,
                "Human is not much larger than the frog.");
        Collider cartGroundProbe = trip.cart.GetComponentInChildren<Collider>();
        bool foundFloor = Physics.Raycast(trip.cart.transform.position + Vector3.up * 5f,
            Vector3.down, out RaycastHit floorHit, 10f, ~0, QueryTriggerInteraction.Ignore);
        Check(trip.cart.IsGrounded, "Cart did not settle on the floor. Position=" + trip.cart.Body.position +
            " velocity=" + trip.cart.Body.linearVelocity + " up=" + trip.cart.transform.up +
            " probe=" + (cartGroundProbe != null ? cartGroundProbe.bounds.ToString("F3") : "missing collider") +
            " cartLayer=" + trip.cart.gameObject.layer + " floorRay=" + (foundFloor ?
                floorHit.collider.name + "@" + floorHit.point + " layer=" + floorHit.collider.gameObject.layer : "no hit") +
            " cart-world-collision=" + Physics.GetIgnoreLayerCollision(LayerMask.NameToLayer(FrogCartLayers.Cart),
                LayerMask.NameToLayer(FrogCartLayers.World)));
        Check(trip.cart.GetComponentInChildren<MeshCollider>() != null &&
            trip.cart.GetComponentInChildren<MeshCollider>().convex, "Cart mesh collider missing.");
        Check(Physics.GetIgnoreLayerCollision(LayerMask.NameToLayer(FrogCartLayers.Ragdoll),
            LayerMask.NameToLayer(FrogCartLayers.Cart)), "Ragdoll should pass through the cart.");
        Check(trip.frog.Grounded, "Frog did not settle on the floor.");
        Check(trip.frog.GetComponent<FrogRigAnimation>().rig != null, "Frog animation missing.");
        SkinnedMeshRenderer frogRenderer = trip.frog.GetComponentInChildren<SkinnedMeshRenderer>();
        Check(frogRenderer != null && frogRenderer.enabled, "Frog renderer is disabled.");
        Check(frogRenderer.bounds.size.y > 0.15f && frogRenderer.bounds.size.y < 0.5f,
            "Frog rendered size is wrong: " + frogRenderer.bounds.size.ToString("F5"));

        Animation animation = trip.frog.GetComponent<FrogRigAnimation>().rig;
        Check(animation.isPlaying, "Frog animation is not playing.");
        File.WriteAllText("Library/FrogCartInspect.request", "Inspect animation during Play.\n");
        float captureDeadline = Time.realtimeSinceStartup + 3f;
        while (File.Exists("Library/FrogCartInspect.request") && Time.realtimeSinceStartup < captureDeadline)
            yield return null;
        ScreenCapture.CaptureScreenshot("Logs/frog-cart-play.png");
        yield return new WaitForEndOfFrame();
        GroceryItem first = trip.groceries[0];
        Check(!trip.CanPickUp(first), "Grocery can be picked up from across the store.");
        Vector3 pickupPosition = first.transform.position + new Vector3(0.4f, 0, 0);
        trip.frog.transform.position = pickupPosition;
        trip.frog.Body.position = pickupPosition;
        trip.frog.Body.linearVelocity = Vector3.zero;
        Physics.SyncTransforms();
        GameObject blocker = GameObject.CreatePrimitive(PrimitiveType.Cube);
        blocker.name = "Pickup line-of-sight test wall";
        blocker.layer = LayerMask.NameToLayer(FrogCartLayers.World);
        blocker.transform.position = (trip.frog.transform.position + Vector3.up * 0.16f + first.transform.position) * 0.5f;
        blocker.transform.localScale = new Vector3(0.05f, 0.7f, 0.7f);
        Physics.SyncTransforms();
        Check(!trip.CanPickUp(first), "Pickup reached through a wall.");
        blocker.GetComponent<Collider>().enabled = false;
        Destroy(blocker);
        Physics.SyncTransforms();
        Check(trip.TryInteract() && trip.Held == first, "Walking grocery pickup failed. Frog=" +
            trip.frog.transform.position + " Item=" + first.transform.position + " nearest=" + trip.NearestGrocery());
        Check(!first.GetComponent<Collider>().enabled, "Held item still collides with the frog.");
        Check(first.gameObject.layer == LayerMask.NameToLayer(FrogCartLayers.Carried), "Held item collision layer is wrong.");
        trip.frog.transform.position += Vector3.back * 0.7f;
        trip.frog.Body.position = trip.frog.transform.position;
        for (int i = 0; i < 3; i++) yield return new WaitForFixedUpdate();
        yield return new WaitForEndOfFrame();
        Check(Vector3.Distance(first.transform.position, first.CarryTarget.TransformPoint(first.CarryOffset)) < 0.03f,
            "Carried grocery did not follow the moving frog.");
        trip.frog.transform.position = trip.cart.transform.position + Vector3.right;
        trip.frog.Body.position = trip.frog.transform.position;
        trip.frog.Body.linearVelocity = Vector3.zero;
        Physics.SyncTransforms();
        Check(trip.StowHeld(), "Loading a held grocery failed.");
        Check(trip.Held == null && trip.inventory.Items.Count == 1, "Held item was not transferred.");
        Check(!trip.inventory.Add(first), "Same grocery added twice.");
        yield return new WaitForFixedUpdate();
        Check(Mathf.Abs(trip.cart.Body.mass - trip.cart.cartMass - first.weight) < 0.01f, "Cargo did not affect rigidbody mass.");

        // Use the entrance's clear acceleration lane. A patrolling shopper
        // crosses the middle aisle near z=-9.5 and would brake this probe.
        trip.cart.transform.position = new Vector3(0f, trip.cart.transform.position.y, -24f);
        trip.cart.Body.position = trip.cart.transform.position;
        trip.frog.transform.position = trip.cart.transform.position + Vector3.right;
        trip.frog.Body.position = trip.frog.transform.position;
        Physics.SyncTransforms();
        Check(trip.frog.TryUseCart(FrogController.TravelMode.Pushing), "Could not push cart.");
        FrogHandleHang handleRagdoll = trip.frog.GetComponent<FrogHandleHang>();
        Check(handleRagdoll != null, "Scripted hang is disconnected from the frog.");
        trip.cart.controlsLocked = true;
        trip.cart.Body.linearVelocity = trip.cart.transform.forward * 7f;
        for (int i = 0; i < 25; i++) yield return new WaitForFixedUpdate();
        yield return new WaitForEndOfFrame();
        Check(handleRagdoll.IsActive, "Fast pushing did not activate the scripted hang. Cart=" +
            trip.cart.transform.position + " speed=" + trip.cart.Speed + " frogMode=" + trip.frog.Mode +
            " grounded=" + trip.cart.IsGrounded + " tripFinished=" + trip.Finished +
            " hangEnabled=" + handleRagdoll.enabled + " rigStatus=" + handleRagdoll.RigStatus +
            " lastUpdate=" + handleRagdoll.LastUpdateTime + " time=" + Time.time +
            " paused=" + FrogPauseMenu.IsPaused);
        Check(handleRagdoll.GripCount == 2, "Both hands must hold the cart handle.");
        Check(Vector3.Distance(handleRagdoll.BodyPosition, trip.cart.transform.position) < 2f,
            "Scripted hang became unstable or detached.");
        ScreenCapture.CaptureScreenshot("Logs/frog-cart-handle-ragdoll.png");
        File.WriteAllText("Library/FrogCartInspect.request", "Inspect the scripted hang.\n");
        float gripDeadline = Time.realtimeSinceStartup + 2f;
        while (File.Exists("Library/FrogCartInspect.request") && Time.realtimeSinceStartup < gripDeadline)
            yield return null;
        yield return new WaitForEndOfFrame();
        Check(handleRagdoll.HandAnchorError < 0.005f, "Hands lost the cart handle: " + handleRagdoll.HandAnchorError);
        Check(Vector3.Distance(first.transform.position, first.CarryTarget.TransformPoint(first.CarryOffset)) < 0.04f,
            "Loaded grocery did not follow the moving cart.");
        ScreenCapture.CaptureScreenshot("Logs/frog-cart-handle-ragdoll.png");
        yield return new WaitForEndOfFrame();
        trip.cart.Body.linearVelocity = trip.cart.Body.angularVelocity = Vector3.zero;
        for (int i = 0; i < 50; i++) yield return new WaitForFixedUpdate();
        Check(!handleRagdoll.IsActive, "Frog did not recover after the cart slowed.");
        trip.cart.controlsLocked = false;
        Check(trip.frog.TryUseCart(FrogController.TravelMode.Riding), "Could not enter cart.");
        Check(trip.frog.Body.isKinematic && trip.cart.playerControlled, "Ride control handoff failed.");
        Check(trip.frog.followCamera.target == trip.cart.transform, "Camera did not follow cart.");
        Check(trip.frog.TryExitCart(), "Could not exit cart in open space.");
        Check(!trip.frog.Body.isKinematic && !trip.cart.playerControlled, "Walking control handoff failed.");
        Check(trip.frog.followCamera.target == trip.frog.transform, "Camera did not follow frog.");

        foreach (ShoppingTrip.ShoppingGoal goal in trip.shoppingList)
        {
            int collected = goal.itemName == first.itemName ? 1 : 0;
            foreach (GroceryItem item in trip.groceries)
            {
                if (collected >= goal.required) break;
                if (item == first || item.itemName != goal.itemName) continue;
                Check(trip.inventory.Add(item), "Could not load required grocery " + item.itemName);
                collected++;
            }
        }
        Check(trip.inventory.Items.Count == 6, "Expected six required groceries in cart.");
        trip.cart.transform.position = new Vector3(trip.checkout.transform.position.x, 0.12f, trip.checkout.transform.position.z);
        trip.cart.Body.position = trip.cart.transform.position;
        trip.cart.Body.linearVelocity = trip.cart.Body.angularVelocity = Vector3.zero;
        Physics.SyncTransforms();
        for (int i = 0; i < 8; i++) yield return new WaitForFixedUpdate();
        Check(trip.Finished && trip.Won, "Stopping at the actual checkout trigger did not win.");
        Check(trip.inventory.Items.Count == 0 && trip.inventory.Weight < 0.01f && trip.cart.cargoWeight < 0.01f,
            "Delivered groceries retained cargo weight.");
        Check(trip.Score >= 600, "Delivery score was not awarded.");

        string sceneName = trip.gameObject.scene.name;
        SceneManager.LoadScene(sceneName);
        yield return null;
        for (int i = 0; i < 4; i++) yield return new WaitForFixedUpdate();
        trip = FindFirstObjectByType<ShoppingTrip>();
        Check(trip != null && !trip.Finished && trip.Integrity == 100 && trip.inventory.Items.Count == 0,
            "Restart did not reset the round.");
        foreach (ShoppingTrip.ShoppingGoal goal in trip.shoppingList) Check(goal.delivered == 0, "Restart retained deliveries.");
        FrogPauseMenu pause = trip.GetComponent<FrogPauseMenu>();
        Check(pause != null, "Pause menu is disconnected.");
        float remaining = trip.TimeRemaining;
        pause.SetPaused(true);
        yield return new WaitForSecondsRealtime(0.05f);
        Check(Time.timeScale == 0f && Mathf.Abs(remaining - trip.TimeRemaining) < 0.001f, "Pause did not stop the round clock.");
        pause.SetPaused(false);
        Check(Time.timeScale == 1f, "Resume did not restore time.");
        Check(trip.bounds != null, "Market bounds are disconnected.");
        // Place the cart close to each wall, while fully inside the building.
        // Mounting a cart already embedded in a wall is not a valid player action.
        Vector3[] walls = { new Vector3(trip.bounds.halfSize.x - 0.85f, 0.12f, -15f), new Vector3(-trip.bounds.halfSize.x + 0.85f, 0.12f, -15f),
            new Vector3(3f, 0.12f, trip.bounds.halfSize.y - 0.85f), new Vector3(3f, 0.12f, -trip.bounds.halfSize.y + 0.85f) };
        for (int wall = 0; wall < walls.Length; wall++)
        {
            trip.cart.transform.position = walls[wall];
            trip.cart.Body.position = walls[wall];
            trip.cart.Body.linearVelocity = trip.cart.Body.angularVelocity = Vector3.zero;
            Vector3 inside = walls[wall];
            inside.y = 0.05f;
            if (wall < 2) inside.x -= Mathf.Sign(inside.x);
            else inside.z -= Mathf.Sign(inside.z);
            trip.frog.transform.position = inside;
            trip.frog.Body.position = inside;
            Physics.SyncTransforms();
            Check(trip.frog.TryUseCart(FrogController.TravelMode.Riding), "Could not mount near wall " + wall +
                " frog=" + trip.frog.transform.position + " cart=" + trip.cart.transform.position +
                " reach=" + trip.CanReachCart() + " mode=" + trip.frog.Mode);
            Check(trip.frog.TryExitCart(), "No safe inside dismount found at wall " + wall);
            Check(trip.bounds.Contains(trip.frog.transform.position, 0.15f), "Dismount escaped wall " + wall);
            yield return new WaitForFixedUpdate();
        }
        Vector3 escaped = new Vector3(trip.bounds.halfSize.x + 8f, -3f, trip.bounds.halfSize.y + 8f);
        trip.cart.transform.position = trip.cart.Body.position = escaped;
        trip.frog.transform.position = trip.frog.Body.position = escaped;
        for (int i = 0; i < 3; i++) yield return new WaitForFixedUpdate();
        Check(trip.bounds.Contains(trip.cart.Body.position) && trip.bounds.Contains(trip.frog.Body.position),
            "Out of bounds bodies were not recovered.");
        Check(!trip.Finished, "Recovery incorrectly ended the round.");
        trip.Damage(100);
        Check(trip.Finished && !trip.Won && trip.cart.controlsLocked, "Zero condition did not end the round.");
    }

    static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    static void Report(bool passed, string details)
    {
        Directory.CreateDirectory("Logs");
        string report = (passed ? "PASS: " : "FAIL: ") + details + "\n";
        File.WriteAllText("Logs/frog-cart-play-validation.txt", report);
        if (passed) Debug.Log(report);
        else Debug.LogError(report);
        EditorApplication.isPlaying = false;
    }
}


#endif
