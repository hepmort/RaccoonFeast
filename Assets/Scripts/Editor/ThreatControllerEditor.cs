#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace RaccoonFeast.EditorTools
{
    [CustomEditor(typeof(ThreatController))]
    public class ThreatControllerEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            DrawDefaultInspector();

            EditorGUILayout.Space(12);
            EditorGUILayout.LabelField("Threat Behaviour Tools", EditorStyles.boldLabel);

            ThreatController threat = (ThreatController)target;

            if (GUILayout.Button("Add Default Behaviour"))
            {
                Undo.RecordObject(threat, "Add Default Threat Behaviour Stack");

                threat.behaviours.Clear();
                threat.behaviours.Add(new RFCaptureCaughtPlayerBehaviour());
                threat.behaviours.Add(new RFChaseVisiblePlayerBehaviour());
                threat.behaviours.Add(new RFInvestigateNoiseBehaviour());
                threat.behaviours.Add(new RFSearchAroundBehaviour());
                threat.behaviours.Add(new RFReturnHomeBehaviour());

                EditorUtility.SetDirty(threat);
            }

            EditorGUILayout.Space(5);

            if (GUILayout.Button("Add Capture"))
            {
                AddBehaviour(threat, new RFCaptureCaughtPlayerBehaviour(), "Add Capture");
            }


            if (GUILayout.Button("Add Chase Visible Player"))
            {
                AddBehaviour(threat, new RFChaseVisiblePlayerBehaviour(), "Add Chase Visible Player");
            }

            if (GUILayout.Button("Add Investigate Noise"))
            {
                AddBehaviour(threat, new RFInvestigateNoiseBehaviour(), "Add Investigate Noise");
            }

            if (GUILayout.Button("Add Search Around"))
            {
                AddBehaviour(threat, new RFSearchAroundBehaviour(), "Add Search Around");
            }

            if (GUILayout.Button("Add Return Home"))
            {
                AddBehaviour(threat, new RFReturnHomeBehaviour(), "Add Return Home");
            }

            serializedObject.ApplyModifiedProperties();
        }

        private static void AddBehaviour(ThreatController threat, RFThreatBehaviour behaviour, string undoName)
        {
            Undo.RecordObject(threat, undoName);

            if (threat.behaviours == null)
                threat.behaviours = new System.Collections.Generic.List<RFThreatBehaviour>();

            threat.behaviours.Add(behaviour);

            EditorUtility.SetDirty(threat);
        }
    }
}
#endif