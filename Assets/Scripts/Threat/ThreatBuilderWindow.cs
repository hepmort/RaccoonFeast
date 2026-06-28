using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

namespace RaccoonFeast.EditorTools
{
    public class ThreatBuilderWindow : EditorWindow
    {
        private GameObject selectedObject;
        private Vector2 scroll;

        [MenuItem("Raccoon Feast/Threats/Threat Builder")]
        public static void Open()
        {
            GetWindow<ThreatBuilderWindow>("Threat Builder");
        }

        private void OnSelectionChange()
        {
            selectedObject = Selection.activeGameObject;
            Repaint();
        }

        private void OnEnable()
        {
            selectedObject = Selection.activeGameObject;
        }

        private void OnGUI()
        {
            scroll = EditorGUILayout.BeginScrollView(scroll);

            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField("Threat Builder", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Selecciona una amenaza en la jerarquía o un prefab. Esta herramienta agrega y ordena los behaviours modulares.",
                MessageType.Info
            );

            EditorGUILayout.Space(6);

            selectedObject = (GameObject)EditorGUILayout.ObjectField(
                "Selected Threat",
                selectedObject,
                typeof(GameObject),
                true
            );

            if (selectedObject == null)
            {
                EditorGUILayout.HelpBox("No hay amenaza seleccionada.", MessageType.Warning);
                EditorGUILayout.EndScrollView();
                return;
            }

            EditorGUILayout.Space(8);

            DrawSelectedInfo();

            EditorGUILayout.Space(12);

            if (GUILayout.Button("Add Recommended Threat Stack", GUILayout.Height(32)))
            {
                AddRecommendedStack(selectedObject);
            }

            EditorGUILayout.Space(8);

            EditorGUILayout.LabelField("Add Individual Behaviour", EditorStyles.boldLabel);

            DrawAddButton<ThreatBehaviourStack>("Behaviour Stack");
            DrawAddButton<ThreatLookController>("Look Controller");
            DrawAddButton<ThreatInvestigateNoiseBehaviour>("Investigate Noise Behaviour");
            DrawAddButton<ThreatSearchAroundBehaviour>("Search Around Behaviour");
            DrawAddButton<ThreatChaseVisiblePlayerBehaviour>("Chase Visible Player Behaviour");
            DrawAddButton<ThreatReturnHomeBehaviour>("Return Home Behaviour");

            EditorGUILayout.Space(12);

            if (GUILayout.Button("Refresh Behaviour Stack"))
            {
                RefreshStack(selectedObject);
            }

            if (GUILayout.Button("Order Threat Components"))
            {
                OrderThreatComponents(selectedObject);
            }

            EditorGUILayout.Space(12);

            DrawCurrentBehaviours();

            EditorGUILayout.EndScrollView();
        }

        private void DrawSelectedInfo()
        {
            EditorGUILayout.LabelField("Selected", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Name", selectedObject.name);

            ThreatController controller = selectedObject.GetComponent<ThreatController>();
            ThreatBehaviourStack stack = selectedObject.GetComponent<ThreatBehaviourStack>();

            if (controller == null)
            {
                EditorGUILayout.HelpBox(
                    "Este objeto no tiene ThreatController. Si este objeto es la amenaza principal, agrégale ThreatController manualmente o desde tu prefab base.",
                    MessageType.Warning
                );
            }
            else
            {
                EditorGUILayout.HelpBox("ThreatController encontrado.", MessageType.None);
            }

            if (stack == null)
            {
                EditorGUILayout.HelpBox("No tiene ThreatBehaviourStack todavía.", MessageType.Warning);
            }
        }

        private void DrawAddButton<T>(string label) where T : Component
        {
            bool hasComponent = selectedObject.GetComponent<T>() != null;

            EditorGUI.BeginDisabledGroup(hasComponent);

            if (GUILayout.Button(hasComponent ? $"{label} already added" : $"Add {label}"))
            {
                AddMissing<T>(selectedObject);
                RefreshStack(selectedObject);
                OrderThreatComponents(selectedObject);
            }

            EditorGUI.EndDisabledGroup();
        }

        private void DrawCurrentBehaviours()
        {
            if (selectedObject == null)
                return;

            ThreatBehaviourBase[] behaviours = selectedObject.GetComponents<ThreatBehaviourBase>();

            EditorGUILayout.LabelField("Current Behaviours", EditorStyles.boldLabel);

            if (behaviours == null || behaviours.Length == 0)
            {
                EditorGUILayout.HelpBox("No hay behaviours instalados.", MessageType.Info);
                return;
            }

            for (int i = 0; i < behaviours.Length; i++)
            {
                ThreatBehaviourBase behaviour = behaviours[i];

                if (behaviour == null)
                    continue;

                EditorGUILayout.BeginVertical("box");
                EditorGUILayout.LabelField(behaviour.DisplayName, EditorStyles.boldLabel);
                EditorGUILayout.LabelField("Type", behaviour.BehaviourType.ToString());
                EditorGUILayout.LabelField("Order", behaviour.ExecutionOrder.ToString());
                EditorGUILayout.EndVertical();
            }
        }

        private static void AddRecommendedStack(GameObject target)
        {
            if (target == null)
                return;

            Undo.RegisterFullObjectHierarchyUndo(target, "Add Recommended Threat Stack");

            AddMissing<ThreatBehaviourStack>(target);
            AddMissing<ThreatLookController>(target);
            AddMissing<ThreatInvestigateNoiseBehaviour>(target);
            AddMissing<ThreatSearchAroundBehaviour>(target);
            AddMissing<ThreatChaseVisiblePlayerBehaviour>(target);
            AddMissing<ThreatReturnHomeBehaviour>(target);

            ThreatBehaviourBase[] behaviours = target.GetComponents<ThreatBehaviourBase>();

            for (int i = 0; i < behaviours.Length; i++)
            {
                if (behaviours[i] != null)
                    behaviours[i].EditorSetup();
            }

            RefreshStack(target);
            OrderThreatComponents(target);

            EditorUtility.SetDirty(target);
        }

        private static T AddMissing<T>(GameObject target) where T : Component
        {
            T component = target.GetComponent<T>();

            if (component != null)
                return component;

            component = Undo.AddComponent<T>(target);

            if (component is ThreatBehaviourBase behaviour)
                behaviour.EditorSetup();

            EditorUtility.SetDirty(target);

            return component;
        }

        private static void RefreshStack(GameObject target)
        {
            if (target == null)
                return;

            ThreatBehaviourStack stack = target.GetComponent<ThreatBehaviourStack>();

            if (stack == null)
                return;

            stack.Refresh();
            EditorUtility.SetDirty(stack);
        }

        private static void OrderThreatComponents(GameObject target)
        {
            if (target == null)
                return;

            ThreatController controller = target.GetComponent<ThreatController>();
            ThreatBehaviourStack stack = target.GetComponent<ThreatBehaviourStack>();
            ThreatLookController look = target.GetComponent<ThreatLookController>();
            ThreatInvestigateNoiseBehaviour investigate = target.GetComponent<ThreatInvestigateNoiseBehaviour>();
            ThreatSearchAroundBehaviour search = target.GetComponent<ThreatSearchAroundBehaviour>();
            ThreatChaseVisiblePlayerBehaviour chase = target.GetComponent<ThreatChaseVisiblePlayerBehaviour>();
            ThreatReturnHomeBehaviour returnHome = target.GetComponent<ThreatReturnHomeBehaviour>();

            Component previous = controller;

            if (previous == null)
                previous = target.transform;

            previous = MoveBelowPrevious(stack, previous);
            previous = MoveBelowPrevious(look, previous);
            previous = MoveBelowPrevious(investigate, previous);
            previous = MoveBelowPrevious(search, previous);
            previous = MoveBelowPrevious(chase, previous);
            previous = MoveBelowPrevious(returnHome, previous);

            RefreshStack(target);
        }

        private static Component MoveBelowPrevious(Component component, Component previous)
        {
            if (component == null)
                return previous;

            if (previous == null)
                return component;

            MoveComponentDirectlyBelow(component, previous);
            return component;
        }

        private static void MoveComponentDirectlyBelow(Component component, Component previous)
        {
            if (component == null || previous == null)
                return;

            GameObject go = component.gameObject;

            for (int safety = 0; safety < 100; safety++)
            {
                Component[] components = go.GetComponents<Component>();

                int componentIndex = -1;
                int previousIndex = -1;

                for (int i = 0; i < components.Length; i++)
                {
                    if (components[i] == component)
                        componentIndex = i;

                    if (components[i] == previous)
                        previousIndex = i;
                }

                if (componentIndex < 0 || previousIndex < 0)
                    return;

                int desiredIndex = previousIndex + 1;

                if (componentIndex == desiredIndex)
                    return;

                if (componentIndex > desiredIndex)
                {
                    ComponentUtility.MoveComponentUp(component);
                }
                else
                {
                    ComponentUtility.MoveComponentDown(component);
                }
            }
        }
    }
}