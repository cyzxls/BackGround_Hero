using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.UI;

namespace TypingHero
{
    public sealed class IconSelectionUI : MonoBehaviour
    {
        [Header("Character")]
        [SerializeField] private PartyManager party;
        [SerializeField] private TMP_Dropdown memberPicker;
        [SerializeField] private Image currentIcon;
        [SerializeField] private TMP_Text currentIconName;

        [Header("Icon palette")]
        [SerializeField] private Transform iconGrid;
        [SerializeField] private Button iconButtonPrefab;
        [SerializeField] private IconData[] availableIcons;
        [SerializeField] private Button clearButton;

        private readonly List<CharacterController> members =
            new List<CharacterController>();

        private CharacterController selected;
        private IconData displayedIcon;

        private void Awake()
        {
            if (party == null || memberPicker == null || currentIcon == null ||
                currentIconName == null || iconGrid == null ||
                iconButtonPrefab == null || clearButton == null)
            {
                Debug.LogError("IconSelectionUI: assign all UI references.", this);
                enabled = false;
                return;
            }

            if (availableIcons == null) return;

            foreach (var icon in availableIcons)
            {
                if (icon == null) continue;

                IconData choice = icon;
                Button button = Instantiate(iconButtonPrefab, iconGrid);
                button.name = "Pick_" + choice.id;

                Image image = button.transform.Find("Icon")?.GetComponent<Image>();
                TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);

                if (image != null)
                {
                    image.sprite = choice.sprite;
                    image.color = choice.tint;
                    image.preserveAspect = true;
                    image.enabled = choice.sprite != null;
                }

                if (label != null) label.text = choice.displayName;
                button.onClick.AddListener(() => Assign(choice));
            }
        }

        private void OnEnable()
        {
            party.Changed += RefreshParty;
            memberPicker.onValueChanged.AddListener(SelectMember);
            clearButton.onClick.AddListener(ClearIcon);
            RefreshParty();
        }

        private void OnDisable()
        {
            if (party != null) party.Changed -= RefreshParty;
            if (memberPicker != null)
                memberPicker.onValueChanged.RemoveListener(SelectMember);
            if (clearButton != null)
                clearButton.onClick.RemoveListener(ClearIcon);

            if (selected != null) selected.Changed -= OnCharacterChanged;
            selected = null;
        }

        public void RefreshParty()
        {
            CharacterController previous = selected;
            members.Clear();
            members.AddRange(party.Snapshot());

            var labels = new List<string>();
            foreach (var hero in members) labels.Add(hero.CharacterName);
            if (labels.Count == 0) labels.Add("No party members");

            memberPicker.ClearOptions();
            memberPicker.AddOptions(labels);

            int index = Mathf.Max(0, members.IndexOf(previous));
            memberPicker.SetValueWithoutNotify(index);
            memberPicker.RefreshShownValue();
            memberPicker.interactable = members.Count > 1;
            SelectMember(index);
        }

        private void SelectMember(int index)
        {
            if (selected != null) selected.Changed -= OnCharacterChanged;

            selected = index >= 0 && index < members.Count ? members[index] : null;

            if (selected != null) selected.Changed += OnCharacterChanged;
            iconGrid.gameObject.SetActive(selected != null);
            DrawSelection();
        }

        private void Assign(IconData icon)
        {
            if (selected != null) selected.AssignIcon(icon);
        }

        private void ClearIcon() => Assign(null);

        private void OnCharacterChanged()
        {
            // HP and MP changes also raise Changed; only redraw for an icon change.
            if (selected != null && displayedIcon != selected.SelectedIcon)
                DrawSelection();
        }

        private void DrawSelection()
        {
            displayedIcon = selected != null ? selected.SelectedIcon : null;
            currentIcon.sprite = displayedIcon != null ? displayedIcon.sprite : null;
            currentIcon.color = displayedIcon != null ? displayedIcon.tint : Color.white;
            currentIcon.preserveAspect = true;
            currentIcon.enabled = currentIcon.sprite != null;
            currentIconName.text = displayedIcon != null
                ? displayedIcon.displayName
                : (selected != null ? "No icon assigned" : "—");
            clearButton.interactable = displayedIcon != null;
        }
    }
}
