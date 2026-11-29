using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using static MetalSlugX.EditorTools.BuilderUtil;

namespace MetalSlugX.EditorTools
{
    /// <summary>Creates the base animator controllers (parameters from AnimParams + placeholder states).</summary>
    public static class AnimatorBuilder
    {
        public const string Folder = "Assets/_Project/Art/Animations";

        private static readonly (string name, AnimatorControllerParameterType type)[] Params =
        {
            ("Speed", AnimatorControllerParameterType.Float), ("Grounded", AnimatorControllerParameterType.Bool),
            ("VelocityY", AnimatorControllerParameterType.Float), ("Crouch", AnimatorControllerParameterType.Bool),
            ("Aim", AnimatorControllerParameterType.Int), ("Fire", AnimatorControllerParameterType.Trigger),
            ("Melee", AnimatorControllerParameterType.Trigger), ("Throw", AnimatorControllerParameterType.Trigger),
            ("Telegraph", AnimatorControllerParameterType.Bool), ("Attack", AnimatorControllerParameterType.Trigger),
            ("AttackId", AnimatorControllerParameterType.Int), ("Dead", AnimatorControllerParameterType.Bool),
            ("DeathVariant", AnimatorControllerParameterType.Int), ("Phase", AnimatorControllerParameterType.Int),
            ("Panic", AnimatorControllerParameterType.Bool)
        };

        public static int Run()
        {
            ResetErrors();
            EnsureFolder(Folder);
            Build("AC_Player", "Idle", "Run", "Jump", "Crouch", "Shoot", "Knife", "Throw", "Death");
            Build("AC_Enemy", "Idle", "Run", "Telegraph", "Shoot", "Death");
            Build("AC_Boss", "Idle", "Run", "Telegraph", "Attack", "Death");
            Build("AC_Prisoner", "Bound", "Freed", "Run");
            AssetDatabase.SaveAssets();
            Log($"AnimatorBuilder done, errors: {Errors}");
            return Errors;
        }

        private static void Build(string name, params string[] states)
        {
            string path = $"{Folder}/{name}.controller";
            var c = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (c == null)
            {
                c = AnimatorController.CreateAnimatorControllerAtPath(path);
                Log("created " + path);
            }
            foreach (var p in Params)
            {
                bool exists = false;
                foreach (var existing in c.parameters) if (existing.name == p.name) exists = true;
                if (!exists) c.AddParameter(p.name, p.type);
            }
            var sm = c.layers[0].stateMachine;
            foreach (var s in states)
            {
                bool exists = false;
                foreach (var cs in sm.states) if (cs.state.name == s) exists = true;
                if (!exists) sm.AddState(s);
            }
            EditorUtility.SetDirty(c);
        }
    }
}
