using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

[CustomPropertyDrawer(typeof(QuestDefinition))]
public sealed class QuestDefinitionDrawer : PropertyDrawer
{
    public override VisualElement CreatePropertyGUI(SerializedProperty property)
    {
        var type = property.FindPropertyRelative(nameof(QuestDefinition.type));
        var title = property.FindPropertyRelative(nameof(QuestDefinition.title));
        var foldout = new Foldout { value = property.isExpanded };
        foldout.RegisterValueChangedCallback(evt =>
        {
            if (evt.target == foldout) property.isExpanded = evt.newValue;
        });
        foldout.Add(new PropertyField(title));
        foldout.Add(new PropertyField(type));

        var materials = Field(property, nameof(QuestDefinition.materials), foldout);
        var enemy = Field(property, nameof(QuestDefinition.enemyPrefab), foldout);
        var location = Field(property, nameof(QuestDefinition.location), foldout);
        var zone = Field(property, nameof(QuestDefinition.zoneName), foldout);
        var radius = Field(property, nameof(QuestDefinition.radius), foldout);
        var item = Field(property, nameof(QuestDefinition.item), foldout);
        var tower = Field(property, nameof(QuestDefinition.towerBlueprint), foldout);
        var amount = Field(property, nameof(QuestDefinition.amount), foldout);
        Field(property, nameof(QuestDefinition.rewards), foldout);
        Field(property, nameof(QuestDefinition.tip), foldout);
        Field(property, nameof(QuestDefinition.tutorialOnly), foldout);

        void Refresh()
        {
            var questType = (QuestType)type.intValue;
            foldout.text = string.IsNullOrWhiteSpace(title.stringValue) ? property.displayName : title.stringValue;
            materials.style.display = Show(questType == QuestType.CollectMaterials);
            enemy.style.display = Show(questType == QuestType.DefeatEnemy);
            location.style.display = Show(questType == QuestType.ReachLocation);
            zone.style.display = Show(questType == QuestType.ReachZone);
            radius.style.display = Show(questType == QuestType.ReachLocation || questType == QuestType.ReachZone);
            item.style.display = Show(questType == QuestType.ObtainItem);
            tower.style.display = Show(questType == QuestType.PlaceTower || questType == QuestType.ObtainBlueprint);
            amount.style.display = Show(questType == QuestType.DefeatEnemy || questType == QuestType.PlaceTower);
        }

        foldout.TrackPropertyValue(type, _ => Refresh());
        foldout.TrackPropertyValue(title, _ => Refresh());
        Refresh();
        return foldout;
    }

    private static PropertyField Field(SerializedProperty property, string name, VisualElement parent)
    {
        var field = new PropertyField(property.FindPropertyRelative(name));
        parent.Add(field);
        return field;
    }

    private static DisplayStyle Show(bool visible) => visible ? DisplayStyle.Flex : DisplayStyle.None;
}
