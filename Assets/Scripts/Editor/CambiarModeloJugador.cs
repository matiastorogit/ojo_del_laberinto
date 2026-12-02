using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class CambiarModeloJugador
{
    private const string RutaHeroMale = "Assets/PolygonDungeonRealms/Prefabs/Characters/Chr_Hero_Male_01.prefab";

    [MenuItem("LAB/Cambiar modelo del jugador/Hero Male")]
    public static void CambiarAHeroMale()
    {
        Cambiar(RutaHeroMale);
    }

    public static void Cambiar(string rutaPrefab)
    {
        var log = new StringBuilder("[CambiarModelo]\n");

        ControladorJugador jugador = Object.FindFirstObjectByType<ControladorJugador>();
        if (jugador == null) { Debug.LogError("[CambiarModelo] No hay ControladorJugador en la escena abierta."); return; }

        Transform raiz = jugador.transform;
        Animator animator = jugador.GetComponent<Animator>();
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(rutaPrefab);
        Animator animatorPrefab = prefab != null ? prefab.GetComponent<Animator>() : null;
        if (animator == null || animatorPrefab == null || animatorPrefab.avatar == null || animatorPrefab.avatar.isHuman == false)
        {
            Debug.LogError("[CambiarModelo] Falta el Animator del jugador o el avatar humanoide de " + rutaPrefab);
            return;
        }

        string nombreModelo = prefab.GetComponentsInChildren<SkinnedMeshRenderer>(false).First().name;
        if (raiz.Find(nombreModelo) != null) { Debug.LogWarning("[CambiarModelo] El jugador ya tiene el modelo " + nombreModelo + "."); return; }

        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName("Cambiar modelo del jugador");
        int grupo = Undo.GetCurrentGroup();

        animator.Rebind();
        var huesoViejo = new Dictionary<Transform, HumanBodyBones>();
        foreach (HumanBodyBones h in System.Enum.GetValues(typeof(HumanBodyBones)))
        {
            if (h == HumanBodyBones.LastBone) continue;
            Transform t = animator.GetBoneTransform(h);
            if (t != null && huesoViejo.ContainsKey(t) == false) huesoViejo.Add(t, h);
        }
        Transform caderasViejas = animator.GetBoneTransform(HumanBodyBones.Hips);
        Transform esqueletoViejo = HijoDirecto(raiz, caderasViejas);
        var mallasViejas = raiz.GetComponentsInChildren<SkinnedMeshRenderer>(true).ToList();
        var contenedoresViejos = new HashSet<Transform> { esqueletoViejo };
        foreach (var m in mallasViejas) contenedoresViejos.Add(HijoDirecto(raiz, m.transform));
        contenedoresViejos.Remove(null);
        log.AppendLine("Modelo actual: " + string.Join(", ", contenedoresViejos.Select(c => c.name)));

        var adjuntos = new List<(Transform t, HumanBodyBones hueso, Transform huesoViejo, Vector3 posRel, Quaternion rotRel)>();
        foreach (Transform t in esqueletoViejo.GetComponentsInChildren<Transform>(true))
        {
            if (huesoViejo.ContainsKey(t) || t.parent == null) continue;
            bool esAdjunto = PrefabUtility.IsAddedGameObjectOverride(t.gameObject) || PrefabUtility.IsPartOfPrefabInstance(t) == false;
            if (esAdjunto == false) continue;
            if (adjuntos.Any(a => t.IsChildOf(a.t))) continue;
            Transform hueso = t.parent;
            while (hueso != null && huesoViejo.ContainsKey(hueso) == false) hueso = hueso.parent;
            if (hueso == null) continue;
            adjuntos.Add((t, huesoViejo[hueso], hueso, hueso.InverseTransformPoint(t.position), Quaternion.Inverse(hueso.rotation) * t.rotation));
        }

        var temporal = (GameObject)PrefabUtility.InstantiatePrefab(prefab, raiz.gameObject.scene);
        Undo.RegisterCreatedObjectUndo(temporal, "Modelo temporal");
        PrefabUtility.UnpackPrefabInstance(temporal, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        temporal.transform.SetPositionAndRotation(raiz.position, raiz.rotation);

        var hijosNuevos = new List<Transform>();
        foreach (Transform hijo in temporal.transform)
            if (hijo.gameObject.activeSelf) hijosNuevos.Add(hijo);
        foreach (Transform hijo in hijosNuevos)
        {
            Vector3 pos = hijo.localPosition; Quaternion rot = hijo.localRotation; Vector3 esc = hijo.localScale;
            Undo.SetTransformParent(hijo, raiz, "Mover modelo");
            hijo.localPosition = pos; hijo.localRotation = rot; hijo.localScale = esc;
        }
        Undo.DestroyObjectImmediate(temporal);
        log.AppendLine("Modelo nuevo: " + string.Join(", ", hijosNuevos.Select(h => h.name)));

        Avatar avatarViejo = animator.avatar;
        Undo.RecordObject(animator, "Avatar");
        animator.avatar = animatorPrefab.avatar;
        animator.Rebind();

        var huesosNuevos = hijosNuevos.SelectMany(h => h.GetComponentsInChildren<Transform>(true)).ToList();
        var poseOriginal = huesosNuevos.Select(t => (t.localPosition, t.localRotation, t.localScale)).ToList();
        var huesosViejos = esqueletoViejo.GetComponentsInChildren<Transform>(true).ToList();
        var poseVieja = huesosViejos.Select(t => (t.localPosition, t.localRotation)).ToList();

        Vector3 raizPos = raiz.localPosition; Quaternion raizRot = raiz.localRotation;
        raiz.SetPositionAndRotation(Vector3.zero, Quaternion.identity);

        var pose = new HumanPose();
        using (var manejadorViejo = new HumanPoseHandler(avatarViejo, raiz))
        using (var manejadorNuevo = new HumanPoseHandler(animator.avatar, raiz))
        {
            manejadorViejo.GetHumanPose(ref pose);
            manejadorNuevo.SetHumanPose(ref pose);
        }

        var colocaciones = new List<(Transform t, Transform huesoNuevo, Vector3 pos, Quaternion rot)>();
        foreach (var a in adjuntos)
        {
            Transform huesoNuevo = animator.GetBoneTransform(a.hueso);
            if (huesoNuevo == null) { log.AppendLine("  ! Sin hueso " + a.hueso + " para " + a.t.name); continue; }
            log.AppendLine("  Pose igualada: mano vieja=" + a.huesoViejo.position.ToString("F2") + " nueva=" + huesoNuevo.position.ToString("F2"));

            Vector3 posMundo = a.huesoViejo.TransformPoint(a.posRel);
            Quaternion rotMundo = a.huesoViejo.rotation * a.rotRel;
            Vector3 posLocal = huesoNuevo.InverseTransformPoint(huesoNuevo.position + (posMundo - a.huesoViejo.position));
            Quaternion rotLocal = Quaternion.Inverse(huesoNuevo.rotation) * rotMundo;
            colocaciones.Add((a.t, huesoNuevo, posLocal, rotLocal));
        }

        raiz.localPosition = raizPos; raiz.localRotation = raizRot;
        for (int i = 0; i < huesosViejos.Count; i++)
        {
            huesosViejos[i].localPosition = poseVieja[i].localPosition;
            huesosViejos[i].localRotation = poseVieja[i].localRotation;
        }

        foreach (var c in colocaciones)
        {
            Undo.SetTransformParent(c.t, c.huesoNuevo, "Mover adjunto");
            Undo.RecordObject(c.t, "Colocar adjunto");
            c.t.localPosition = c.pos;
            c.t.localRotation = c.rot;
            log.AppendLine("  Adjunto " + c.t.name + " -> " + c.huesoNuevo.name + " localPos=" + c.pos.ToString("F3") + " localRot=" + c.rot.eulerAngles.ToString("F1"));
        }

        for (int i = 0; i < huesosNuevos.Count; i++)
        {
            huesosNuevos[i].localPosition = poseOriginal[i].localPosition;
            huesosNuevos[i].localRotation = poseOriginal[i].localRotation;
            huesosNuevos[i].localScale = poseOriginal[i].localScale;
        }

        SkinnedMeshRenderer mallaNueva = hijosNuevos.Select(h => h.GetComponent<SkinnedMeshRenderer>()).FirstOrDefault(m => m != null);
        int reasignadas = 0;
        foreach (var comp in Object.FindObjectsByType<Component>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (comp == null || comp is Transform) continue;
            if (contenedoresViejos.Any(v => comp.transform.IsChildOf(v))) continue;
            var so = new SerializedObject(comp);
            var p = so.GetIterator();
            bool cambio = false;
            while (p.Next(true))
            {
                if (p.propertyType != SerializedPropertyType.ObjectReference || p.objectReferenceValue == null) continue;
                Transform t = p.objectReferenceValue is Component c ? c.transform : (p.objectReferenceValue as GameObject)?.transform;
                if (t == null || contenedoresViejos.Any(v => t.IsChildOf(v)) == false) continue;

                Object nuevo = null;
                if (p.objectReferenceValue is SkinnedMeshRenderer || p.objectReferenceValue is Renderer) nuevo = mallaNueva;
                else if (huesoViejo.TryGetValue(t, out HumanBodyBones h))
                {
                    Transform hn = animator.GetBoneTransform(h);
                    if (hn != null) nuevo = p.objectReferenceValue is GameObject ? (Object)hn.gameObject : p.objectReferenceValue is Transform ? hn : hn.GetComponent(p.objectReferenceValue.GetType());
                }
                if (nuevo != null) { p.objectReferenceValue = nuevo; cambio = true; reasignadas++; log.AppendLine("  Ref " + comp.GetType().Name + "." + p.propertyPath + " -> " + nuevo.name); }
                else log.AppendLine("  ! Ref sin equivalente: " + comp.GetType().Name + "." + p.propertyPath + " (" + t.name + ")");
            }
            if (cambio) { Undo.RecordObject(comp, "Reasignar"); so.ApplyModifiedProperties(); }
        }

        foreach (Transform v in contenedoresViejos)
        {
            Undo.RecordObject(v.gameObject, "Ocultar modelo viejo");
            v.gameObject.SetActive(false);
        }

        Undo.CollapseUndoOperations(grupo);
        EditorSceneManager.MarkSceneDirty(raiz.gameObject.scene);
        log.AppendLine("Referencias reasignadas: " + reasignadas + ". Modelo viejo desactivado.");
        Debug.Log(log.ToString());
    }

    private static Transform HijoDirecto(Transform raiz, Transform descendiente)
    {
        Transform t = descendiente;
        while (t != null && t.parent != raiz) t = t.parent;
        return t;
    }
}
