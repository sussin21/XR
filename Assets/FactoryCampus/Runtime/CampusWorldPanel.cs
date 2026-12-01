using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace FactorySafety.Campus
{
    internal sealed class CampusWorldPanel
    {
        const float UnitsPerPixel = .01f;
        readonly UIDocument document;
        readonly PanelSettings settings;
        readonly BoxCollider clickSurface;
        bool acceptsInput;
        readonly List<VisualElement> items = new();
        readonly VisualElement root;
        readonly Vector2 size;
        VisualElement parent;
        string screen;
        int cursor;

        public Vector2 Offset;
        public float Scale = 1;
        TextField reportField;
        public bool EditingText => reportField != null &&
            root.panel?.focusController.focusedElement is VisualElement focused &&
            (focused == reportField || reportField.Contains(focused));

        public CampusWorldPanel(Transform owner, string name, bool interactive = true)
        {
            size = new Vector2(1280, 800);
            var board = new GameObject(name);
            board.SetActive(false);
            board.layer = interactive ? 31 : 0;
            board.transform.SetParent(owner, false);
            var template = Resources.Load<PanelSettings>("CampusXR/Kiosk Panel Settings");
            settings = template != null ? Object.Instantiate(template) : ScriptableObject.CreateInstance<PanelSettings>();
            settings.name = name + " Settings";
            settings.renderMode = PanelRenderMode.WorldSpace;
            settings.themeStyleSheet = Resources.Load<ThemeStyleSheet>("CampusRuntimeTheme");
            document = board.AddComponent<UIDocument>();
            document.panelSettings = settings;
            document.worldSpaceSizeMode = WorldSpaceSizeMode.Fixed;
            document.worldSpaceSize = size;
            if (interactive && template != null)
            {
                clickSurface = board.AddComponent<BoxCollider>();
                clickSurface.isTrigger = true;
                clickSurface.size = new Vector3(size.x, size.y, 2) * UnitsPerPixel;
                clickSurface.enabled = false;
            }
            board.SetActive(true);
            root = document.rootVisualElement;
            root.pickingMode = PickingMode.Ignore;
            root.style.color = new Color(.90f, .95f, 1);
        }

        public void Mount(Vector3 center, Quaternion rotation, float width)
        {
            document.transform.SetPositionAndRotation(center, rotation);
            document.transform.localScale = Vector3.one * (width / (size.x * UnitsPerPixel));
        }

        public bool Hit(Ray ray)
        {
            var screenTransform = document.transform;
            var plane = new Plane(-screenTransform.forward, screenTransform.position);
            if (!plane.Raycast(ray, out float distance) || distance > 3.5f) return false;
            Vector3 hit = screenTransform.InverseTransformPoint(ray.GetPoint(distance));
            return Mathf.Abs(hit.x) <= size.x * UnitsPerPixel * .5f &&
                Mathf.Abs(hit.y) <= size.y * UnitsPerPixel * .5f;
        }

        public void ClearFocus()
        {
            if (EditingText) (root.panel.focusController.focusedElement as VisualElement)?.Blur();
        }

        public void SetInteractive(bool value)
        {
            acceptsInput = value;
            if (!value) ClearFocus();
            if (clickSurface != null && clickSurface.enabled != value) clickSurface.enabled = value;
        }

        public void Begin(string page)
        {
            if (page != screen)
            {
                root.Clear();
                items.Clear();
                reportField = null;
                screen = page;
            }
            parent = root;
            Offset = Vector2.zero;
            Scale = 1;
            cursor = 0;
        }

        public void FollowForFeedback(Camera camera)
        {
            float distance = Mathf.Max(.16f, camera.nearClipPlane + .075f);
            var eye = camera.transform;
            var transform = document.transform;
            transform.SetPositionAndRotation(eye.position + eye.forward * distance, eye.rotation);
            float height = 2 * distance * Mathf.Tan(camera.fieldOfView * Mathf.Deg2Rad * .5f);
            transform.localScale = Vector3.one * (.94f * Mathf.Min(height / size.y, height * camera.aspect / size.x) / UnitsPerPixel);
        }

        public void Dispose()
        {
            Object.Destroy(document.gameObject);
            Object.Destroy(settings);
        }

        public void End()
        {
            for (int i = cursor; i < items.Count; i++) items[i].style.display = DisplayStyle.None;
        }

        T Item<T>(string kind, Rect rect) where T : VisualElement, new()
        {
            VisualElement item = cursor < items.Count ? items[cursor] : null;
            if (item != null && (item.name != kind || item.parent != parent))
            {
                item.RemoveFromHierarchy();
                item = null;
            }
            if (item == null)
            {
                item = new T { name = kind };
                parent.Add(item);
                if (cursor == items.Count) items.Add(item);
                else items[cursor] = item;
            }
            cursor++;
            item.style.display = DisplayStyle.Flex;
            item.style.position = Position.Absolute;
            item.style.left = rect.x * Scale + Offset.x;
            item.style.top = rect.y * Scale + Offset.y;
            item.style.width = rect.width * Scale;
            item.style.height = rect.height * Scale;
            return (T)item;
        }

        public void Fill(Rect rect, Color color)
        {
            var item = Item<VisualElement>("surface", rect);
            item.pickingMode = PickingMode.Ignore;
            item.style.backgroundColor = color;
        }

        public void Label(Rect rect, string value, int size = 19)
        {
            var label = Item<Label>("label", rect);
            label.pickingMode = PickingMode.Ignore;
            label.style.fontSize = size * Scale;
            label.style.unityFontStyleAndWeight = size >= 25 ? FontStyle.Bold : FontStyle.Normal;
            label.style.whiteSpace = WhiteSpace.Normal;
            label.style.unityTextAlign = TextAnchor.MiddleLeft;
            label.text = value;
        }

        public bool Button(Rect rect, string value, bool enabled = true)
        {
            var button = Item<Button>("action", rect);
            if (button.userData is not PendingClick click)
            {
                click = new PendingClick();
                button.userData = click;
                button.clicked += click.Queue;
                button.style.backgroundColor = new Color(.09f, .29f, .34f);
                button.style.color = Color.white;
                button.style.whiteSpace = WhiteSpace.Normal;
            }
            button.text = value;
            button.style.fontSize = 19 * Scale;
            button.SetEnabled(enabled);
            bool pending = click.Value;
            click.Value = false;
            return acceptsInput && enabled && pending;
        }

        public bool Toggle(Rect rect, bool current, string label)
            => Button(rect, (current ? "[X]  " : "[  ]  ") + label) ? !current : current;

        public string TextArea(Rect rect, string value, string hint)
        {
            var field = Item<TextField>("report", rect);
            if (field.userData == null)
            {
                field.userData = this;
                field.multiline = true;
                field.maxLength = 500;
                field.textEdition.placeholder = hint;
                field.SetValueWithoutNotify(value);
                field.style.fontSize = 18;
            }
            reportField = field;
            return field.value;
        }

        public void Preview(Rect rect, Texture image)
        {
            var preview = Item<UnityEngine.UIElements.Image>("worker-preview", rect);
            preview.pickingMode = PickingMode.Ignore;
            preview.scaleMode = ScaleMode.ScaleToFit;
            preview.image = image;
        }

        public void BeginScroll(Rect rect, float height)
        {
            var scroll = Item<ScrollView>("journal-scroll", rect);
            scroll.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            scroll.contentContainer.style.height = Mathf.Max(rect.height, height);
            parent = scroll.contentContainer;
        }

        public void EndScroll() => parent = root;

        sealed class PendingClick
        {
            public bool Value;
            public void Queue()
            {
                Value = true;
                CampusAudio.Play("Switch");
            }
        }
    }
}
