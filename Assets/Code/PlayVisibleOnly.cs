#if UNITY_EDITOR

using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using System.Collections.Generic;

[InitializeOnLoad]
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // Unity 7 siap: statis di sini aman/di-reset sendiri (lihat README)
public static class PlayVisibleOnly
{
    // ============================================================
    // SETTINGS
    // ============================================================

    private const bool DEFAULT_ENABLED = true;


    // ============================================================
    // HIDDEN OBJECTS
    //
    // Disimpan SEBELUM masuk Play.
    // ============================================================

    private static readonly List<GameObject> hiddenObjects =
        new List<GameObject>();


    // ============================================================
    // ORIGINAL GRAPHIC STATE
    //
    // Menyimpan cull state setiap Graphic yang kita ubah.
    // ============================================================

    private static readonly Dictionary<Graphic, bool> graphicStates =
        new Dictionary<Graphic, bool>();


    // ============================================================
    // ORIGINAL CAMERA STATE
    // ============================================================

    private static readonly Dictionary<Camera, CameraState> cameraStates =
        new Dictionary<Camera, CameraState>();


    // ============================================================
    // INITIALIZE
    // ============================================================

    static PlayVisibleOnly()
    {
        EditorApplication.playModeStateChanged +=
            OnPlayModeStateChanged;


        EditorApplication.quitting +=
            RestoreEverything;
    }


    // ============================================================
    // PLAY MODE STATE
    // ============================================================

    private static void OnPlayModeStateChanged(
        PlayModeStateChange state
    )
    {
        // ========================================================
        // SEBELUM MASUK PLAY
        //
        // HANYA membaca 👁 Hidden.
        // BELUM menyentuh object.
        // ========================================================

        if (
            state ==
            PlayModeStateChange.ExitingEditMode
        )
        {
            if (!IsEnabled())
                return;


            CaptureHiddenObjects();
        }


        // ========================================================
        // SUDAH MASUK PLAY
        //
        // BARU sekarang visual disembunyikan.
        // ========================================================

        if (
            state ==
            PlayModeStateChange.EnteredPlayMode
        )
        {
            if (!IsEnabled())
                return;


            ApplyHiddenObjects();

            ApplyTestCamera();
        }


        // ========================================================
        // SEBELUM KELUAR PLAY
        // ========================================================

        if (
            state ==
            PlayModeStateChange.ExitingPlayMode
        )
        {
            RestoreEverything();
        }
    }


    // ============================================================
    // CAPTURE HIDDEN OBJECTS
    //
    // Membaca status 👁️ SATU PER SATU.
    //
    // Parent tidak otomatis membuat child ikut masuk daftar.
    // ============================================================

    private static void CaptureHiddenObjects()
    {
        hiddenObjects.Clear();


        GameObject[] objects =
            Object.FindObjectsByType<GameObject>(
                FindObjectsInactive.Include
            );


        foreach (GameObject obj in objects)
        {
            if (obj == null)
                continue;


            // ----------------------------------------------------
            // Jangan sentuh asset / prefab.
            // ----------------------------------------------------

            if (EditorUtility.IsPersistent(obj))
                continue;


            // ----------------------------------------------------
            // BACA OBJECT INI SAJA.
            //
            // false = jangan ikut descendants.
            // ----------------------------------------------------

            bool hidden =
                SceneVisibilityManager.instance.IsHidden(
                    obj,
                    false
                );


            if (!hidden)
                continue;


            hiddenObjects.Add(obj);
        }
    }


    // ============================================================
    // APPLY HIDDEN OBJECTS
    //
    // Tidak menggunakan SetActive().
    //
    // Hanya Graphic milik object yang Hidden yang dicull.
    // ============================================================

    private static void ApplyHiddenObjects()
    {
        graphicStates.Clear();


        foreach (GameObject obj in hiddenObjects)
        {
            if (obj == null)
                continue;


            // ----------------------------------------------------
            // Graphic MILIK OBJECT INI SAJA.
            //
            // Tidak mengambil child.
            // ----------------------------------------------------

            Graphic[] graphics =
                obj.GetComponents<Graphic>();


            foreach (Graphic graphic in graphics)
            {
                if (graphic == null)
                    continue;


                // ------------------------------------------------
                // Simpan state asli.
                // ------------------------------------------------

                graphicStates[graphic] =
                    graphic.canvasRenderer.cull;


                // ------------------------------------------------
                // HANYA sembunyikan geometry.
                //
                // GameObject tetap Active.
                // ------------------------------------------------

                graphic.canvasRenderer.cull =
                    true;
            }
        }
    }


    // ============================================================
    // CAMERA
    //
    // Background testing = hitam.
    // ============================================================

    private static void ApplyTestCamera()
    {
        cameraStates.Clear();


        Camera[] cameras =
            Object.FindObjectsByType<Camera>(
                FindObjectsInactive.Include
            );


        foreach (Camera camera in cameras)
        {
            if (camera == null)
                continue;


            if (EditorUtility.IsPersistent(camera))
                continue;


            // ----------------------------------------------------
            // Simpan state asli.
            // ----------------------------------------------------

            cameraStates[camera] =
                new CameraState(camera);


            // ----------------------------------------------------
            // Background testing.
            // ----------------------------------------------------

            camera.clearFlags =
                CameraClearFlags.SolidColor;


            camera.backgroundColor =
                Color.black;
        }
    }


    // ============================================================
    // RESTORE EVERYTHING
    //
    // Tidak mengubah:
    //
    // - activeSelf
    // - activeInHierarchy
    // - hierarchy
    // - position
    // - scale
    // - visibility Scene Editor
    //
    // Hanya mengembalikan renderer yang kita ubah.
    // ============================================================

    private static void RestoreEverything()
    {
        // ========================================================
        // RESTORE GRAPHIC
        // ========================================================

        foreach (
            KeyValuePair<Graphic, bool> item
            in graphicStates
        )
        {
            Graphic graphic =
                item.Key;


            if (graphic == null)
                continue;


            graphic.canvasRenderer.cull =
                item.Value;
        }


        // ========================================================
        // RESTORE CAMERA
        // ========================================================

        foreach (
            KeyValuePair<Camera, CameraState> item
            in cameraStates
        )
        {
            Camera camera =
                item.Key;


            if (camera == null)
                continue;


            item.Value.Restore(camera);
        }


        // ========================================================
        // CLEAR
        // ========================================================

        graphicStates.Clear();

        cameraStates.Clear();

        hiddenObjects.Clear();
    }


    // ============================================================
    // ENABLE / DISABLE
    // ============================================================

    private static bool IsEnabled()
    {
        return EditorPrefs.GetBool(
            "PlayVisibleOnly.Enabled",
            DEFAULT_ENABLED
        );
    }


    // ============================================================
    // MENU
    // ============================================================

    [MenuItem(
        "Tools/Play Visible Only/Enabled",
        false,
        0
    )]
    private static void ToggleEnabled()
    {
        bool enabled =
            !IsEnabled();


        EditorPrefs.SetBool(
            "PlayVisibleOnly.Enabled",
            enabled
        );


        Debug.Log(
            "Play Visible Only: " +
            (enabled ? "ON" : "OFF")
        );
    }


    // ============================================================
    // MENU CHECKMARK
    // ============================================================

    [MenuItem(
        "Tools/Play Visible Only/Enabled",
        true,
        0
    )]
    private static bool ToggleEnabledValidate()
    {
        Menu.SetChecked(
            "Tools/Play Visible Only/Enabled",
            IsEnabled()
        );


        return true;
    }


    // ============================================================
    // CAMERA STATE
    // ============================================================

    private class CameraState
    {
        private readonly CameraClearFlags clearFlags;

        private readonly Color backgroundColor;


        public CameraState(Camera camera)
        {
            clearFlags =
                camera.clearFlags;


            backgroundColor =
                camera.backgroundColor;
        }


        public void Restore(Camera camera)
        {
            camera.clearFlags =
                clearFlags;


            camera.backgroundColor =
                backgroundColor;
        }
    }
}

#endif