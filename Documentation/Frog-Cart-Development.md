# Frog Cart

Open `Assets/Scenes/SampleScene.unity`. The existing scene is upgraded through Unity Editor APIs; asset GUIDs and model prefab connections are retained. `Documentation/Backups/SampleScene.before-frog-cart.unity` preserves the original scene outside the imported Assets tree.

## Controls

| Control | Action |
| --- | --- |
| WASD / arrows | Walk; steer and push the cart when attached |
| Shift | Sprint on foot; cardboard brake while using the cart |
| Space | Jump on foot; drift with the cart |
| E | Pick up/load groceries, push the cart, or dismount |
| F | Ride the cart, or dismount |
| Q | Drop a held grocery |
| T | Right a tipped cart nearby |
| + / - / scroll wheel | Adjust cart speed limit, 3–18 m/s |
| Right mouse + move | Gentle camera pan, sensitivity 0.1 |
| Left click | Nearby grocery/cart/checkout/shopper interaction |
| Escape | Pause, resume, speed setting and restart menu |
| R | Restart the trip |

Collect two Apples, two Bread and two Milk. Carry groceries to the cart, load them, and stop inside the green checkout zone to deliver. Complete the list before closing time. Significant crashes reduce cart condition. An empty condition meter or expired timer ends the round.

## Current implementation

- Unity 6000.3.18f1, URP 17.3.0. Existing legacy input APIs are retained under the project's Both input setting. No packages were installed.
- The original `PlayerCart`, `CartCamera`, `GeometryTiler` and `StaminaBar` were extended or preserved rather than replaced wholesale.
- The frog has an independent Rigidbody controller, smoothed input/turning, sprint, buffered/coyote jumping, landing squash, carry reach, riding brace, and spring reactions to cart motion.
- Fast pushing uses `FrogHandleHang`: deterministic scripted body swing and locked hand IK. It creates no physics bodies or joints. It preserves the former component's asset GUID and serialized references. `Hand Spacing` is the total distance between both hands, default **0.2m**. Handle center is **(0, 0.776000023, -0.514999986)** in cart space.
- Groceries use an explicit carry target, physics-step kinematic following and a final render pose; they do not rely on parenting a Rigidbody beneath a moving player/cart.
- Cart inventory changes Rigidbody mass, acceleration and braking response. Cart collisions use convex mesh colliders fitted to the imported cart meshes; wall contact stops motor acceleration into the wall while allowing reverse/sideways motion.
- `MarketBounds` prevents dismount positions outside the store or across a wall, limits outward walking, and returns escaped/fallen bodies to safe positions. Camera follow remains independent of cart tipping.
- Named collision layers separate world, cart, frog, groceries, carried groceries and interaction triggers. The old ragdoll layer remains reserved for compatibility; scripted hanging uses no physics proxy bodies. Carried groceries collide with nothing, while dropped groceries resume physical collision.
- The camera smoothly switches between tiny-frog and cart presets, anticipates steering/motion, changes distance/FOV with speed, avoids geometry and offers gentle RMB panning.
- Mouse interactions share keyboard range/line-of-sight validation. Hover tint, tooltips and arrow/hand cursors identify usable objects. HUD regions block world clicks.

## Assets and world

The Food Kit supplies actual apple, loaf and carton models and their palette. Pixel Adventure art skins the HUD, pause/restart buttons and status panels. Cursor Pixel Pack supplies arrow/hand cursors. Original grocery objects, weights and objective references survive visual replacement.

The world upgrade constructs a 100m windowed supermarket over a 104m floor, a roof, nine shadow-free interior lights, emissive ceiling fixtures, stocked aisles, freezer banks, displays and fenced cart parking. Both building packs supply the visible exterior neighborhood, including roads and fifteen buildings. Clear central routes to the original groceries and checkout remain.

The frog's visual height is about 0.22m. Twelve varied chibi humans are about 1.85–2.03m tall; ten patrol clear aisles, with a cashier and greeter. Their supplied idle/walk/greeting clips are used. Human and frog scaling measures posed vertices with `BakeMesh(mesh, true)`, avoiding inflated import envelopes and double-counted FBX scale.

`GeometryTiler.RefreshCollisionBounds()` fits its BoxCollider to local generated mesh bounds, so transform scale also scales collision. Generate and reload/Play refresh it; the Inspector offers **Regenerate Mesh + Collision** and **Refresh Collision Bounds**. The floor is baked rather than generated at runtime; its mesh was reduced from 115,000 to 11,776 vertices while expanding its footprint.

## Effects and web profile

Cart drifting produces limited skid trails and dust; collisions add a small camera impact. Effects cap particle counts and avoid extra real-time shadow lights. Static environment renderers are marked for batching; dynamic actors/items remain dynamic.

Web players use the existing mobile URP pipeline at 0.8 render scale, short hard shadows, no MSAA, and a 60fps target. The Web builder enables gzip with decompression fallback, data caching, single-threaded WebAssembly and managed/engine stripping. An installed Web module is required; this project already has one.

The Web player logs a five-second measured FPS sample after a five-second warmup. A target of 60fps is not a measured performance claim; use actual browser results.

## Validation and authoring tools

The **Frog Cart** menu provides:

- **Prepare Scene** — idempotent scene construction/upgrades, preserving existing gameplay objects.
- **Validate Scene** — references, missing scripts, models/animation, layers, convex cart collider, objective sufficiency, world/shoppers, baked floor collision and absence of ragdoll joints.
- **Run Play Mode Smoke Test** — real-scene checks for pickup reach/occlusion, moving carry, cart cargo following, scripted hand lock/recovery, inventory mass/duplicates, riding/dismounting, checkout victory, restart, pause, four boundary-wall dismounts, bounds recovery and defeat.
- **Capture Scene Diagnostics** — actual frog/animation/camera data and camera render.
- **Build Web Game** — create `Builds/WebGL`; queues until Play stops and the scene is saved.
- **Start/Stop Web Preview Server** — serve the build at `http://localhost:8793/`.

Results live under `Logs/frog-cart-scene-validation.txt`, `Logs/frog-cart-play-validation.txt`, `Logs/frog-cart-diagnostics.txt` and `Logs/frog-cart-web-build.txt`. `Tools/validate_compile.py` checks C# against installed Unity references; `--player` checks runtime scripts without Editor code. Compilation alone does not verify asset import, rendering, physics or a Web build.

Local development requests are narrow, single-purpose files under `Library`: `FrogCartScene.request`, `FrogCartInspect.request`, `FrogCartSmokeTest.request`, `FrogCartRefresh.request`, and `FrogCartWebBuild.request`. They are not general code execution interfaces. Tests do not interrupt an active Play session.

Early batch attempts failed because the environment could not connect Unity's local IPC/licensing/Package Manager services. The desktop Editor successfully imported and baked earlier stages. Current completion claims must use the latest actual validation/build logs, not stale results from an earlier scene revision.
