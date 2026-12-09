
using UnityEngine;
using UnityEngine.Video;

[CreateAssetMenu(
    fileName = "NewExitCharacter",
    menuName = "Strawberry And Steel/Exit/Character Definition"
)]
public class ExitCharacterDefinition : ScriptableObject
{
    [Header("Character Information")]
    [SerializeField] private string characterName;

    [Header("Character Visuals")]
    [SerializeField] private Sprite characterIcon;
    [SerializeField] private VideoClip exitVideo;

    [Header("Farewell Messages")]
    [TextArea(2, 4)]
    [SerializeField] private string[] farewellMessages;

    public string CharacterName => characterName;
    public Sprite CharacterIcon => characterIcon;
    public VideoClip ExitVideo => exitVideo;
    public string[] FarewellMessages => farewellMessages;
}
