# Unity setup — Proxima Centauri

Tested on Windows with Unity 6000.6.1f1 and Universal Render Pipeline 17.6.0. Other versions, Built-in, HDRP, mobile, VR and consoles have not been tested.

1. Use a URP project with URP 17.6.0 installed. Import `Proxima_Centauri_Unity_URP.unitypackage`, or copy the complete `Assets/Proxima_Centauri` folder and its `.meta` file from the Unity Assets ZIP.
2. Drag `Assets/Proxima_Centauri/Prefabs/Proxima_Centauri.prefab` into an empty scene. It contains the mesh, animated material and a radius-1 SphereCollider. No demo-scene references or runtime scripts are needed.
3. For the supplied demonstration, open `Scenes/Overview.unity`. The supplied `Settings/ProximaPipeline.asset` is an optional URP pipeline for this demo; assign it in Graphics/Quality settings if your project has no URP pipeline. Existing compatible URP pipelines can use the star shader directly.
4. Enter Play mode. `M_Proxima_Animated` uses shader `Proxima/Animated Plasma URP`. Speed 1 gives a 40-second loop. Speed 0 freezes it. Surface Flow controls local distortion; Emission changes brightness. Do not set the hidden diagnostic Preview Time property in normal use; its live setting is -1.

The star is a normalized 2 m diameter prop, pivot at the centre, +Y up, root position/rotation 0 and scale 1. Uniformly scale it to your scene. One mesh, 6,912 triangles, 3,750 imported vertices (UV seam splits), one UV channel, one prefab, one material, one 4,096 × 2,048 sRGB latlong texture. Shader coordinates use normalized local position, so the material continues to work with uniform scaling. Nonuniform scaling changes the sphere's intended shape.

The unlit material supplies its own visible emission and view-dependent limb darkening; it does not illuminate nearby objects. Bloom is a camera/post-processing effect. The overview includes subtle Bloom; your own camera needs post-processing and a Bloom volume to show it. The SphereCollider is a simple approximation of the spherical surface and can be disabled for a background-only star. No Rigidbody, Animator, skeletal rig, mesh animation clips or extra LOD levels are included.

The engine shader preserves the baked surface pattern with a periodic object-space noise warp. It is an engine adaptation of the Blender procedural material, not a node-for-node translation; evolution and tonemapping can differ. FBX/OBJ alone contain the static UV-atlas snapshot and do not contain this shader. The native Unity mesh is a real `.asset`, so Blender or an FBX importer is not required at runtime.

No external downloads, API keys or runtime plugins are needed. Dependencies: Unity URP 17.6.0 and the assets inside `Assets/Proxima_Centauri`. PNG is imported as sRGB, U repeat, V clamp, mipmaps enabled. No normal, AO, metallic or roughness maps are claimed; this is an emissive unlit effect.
