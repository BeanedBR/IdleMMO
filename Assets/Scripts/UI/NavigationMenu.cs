using Assets.Data.Items;
using Assets.Scripts.UI.Banking;
using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Assets.Scripts.UI
{
    public class NavigationMenu : MonoBehaviour
    {
        [Serializable]
        private class Tab
        {
            public Button button;
            public GameObject panel;
        }

        [SerializeField, Tooltip("Each side button and the tab it opens")]
        private Tab[] tabs;

        [SerializeField, Tooltip("The starting tab the game opens on. 0 = first")]
        private int startingTab;

        [SerializeField, Range(0f, 1f), Tooltip("How much darker the selected button will be (0 = no change, 1 = black")]
        private float selectedDarkness = 0.3f;

        // Each button's own colour, read from it's image at the start of play
        private Color[] originalColours;

        private void Awake()
        {
            originalColours = new Color[tabs.Length];

            for (int i = 0; i < tabs.Length; i++)
            {
                originalColours[i] = tabs[i].button.image.color;

                int index = i;
                tabs[i].button.onClick.AddListener(() => ShowTab(index));
            }
        }

        private void Start()
        {
            ShowTab(startingTab);
        }

        public void ShowTab(int index)
        {
            for (int i = 0; i < tabs.Length; i++)
            {
                bool isSelected = i == index;

                tabs[i].panel.SetActive(isSelected);
                tabs[i].button.image.color = isSelected ? Darken(originalColours[i]) : originalColours[i];
            }
        }

        private Color Darken(Color colour)
        {
            float brightness = 1f - selectedDarkness;
            return new Color(colour.r * brightness, colour.g * brightness, colour.b * brightness, colour.a);
        }
    }
}