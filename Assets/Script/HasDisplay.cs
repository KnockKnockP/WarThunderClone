using System.Collections.Generic;
using static System.Linq.Enumerable;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Pool;

namespace WarThunderClone
{
    internal sealed class HasDisplay : MonoBehaviour
    {
        [Header("Dependencies"), SerializeField] private RectTransform plot = null;
        [SerializeField] private HasContactIcon contactPrefab = null;
        private Agm88Seeker _seeker;
        private readonly Dictionary<Agm88Contact, HasContactIcon> _icons = new();

        private static void RemoveIcon(HasContactIcon icon)
        {
            icon.gameObject.SetActive(false);
            Destroy(icon.gameObject);
        }
        
        private void OnDisable()
        {
            ClearIcons();
            _seeker = null;
        }

        internal void SetSeeker(Agm88Seeker seeker)
        {
            if (_seeker != seeker)
            {
                ClearIcons();
                _seeker = seeker;
            }

            if (_seeker == null || !_seeker.isActiveAndEnabled)
            {
                ClearIcons();
                return;
            }

            using (HashSetPool<Agm88Contact>.Get(out HashSet<Agm88Contact> expiredContacts))
            {
                expiredContacts.UnionWith(_icons.Keys);
                foreach (Agm88Contact contact in _seeker.Contacts)
                {
                    if (!_icons.TryGetValue(contact, out HasContactIcon icon))
                    {
                        icon = Instantiate(contactPrefab, plot);
                        icon.Initialize(this, contact);
                        _icons.Add(contact, icon);
                    }

                    bool visible = TryGetPosition(contact,
                                                  icon.RectTransform.rect.size * 0.5f,
                                                  out Vector2 position);
                    icon.gameObject.SetActive(visible);
                    if (visible)
                        icon.RectTransform.anchoredPosition = position;

                    expiredContacts.Remove(contact);
                }

                foreach (Agm88Contact contact in expiredContacts)
                {
                    RemoveIcon(_icons[contact]);
                    _icons.Remove(contact);
                }
            }

            UpdateSelection();
        }

        internal void SelectContact(HasContactIcon icon, PointerEventData eventData)
        {
            if (_seeker == null ||
                !_icons.TryGetValue(icon.Contact, out HasContactIcon current) ||
                current != icon)
                return;

            bool passedThrough = icon.Contact == _seeker.SelectedContact && TrySelectContactBehind(icon, eventData);
            if (passedThrough)
                icon.transform.SetAsFirstSibling();
            else if (!_seeker.TrySelectContact(icon.Contact))
                return;

            UpdateSelection();
        }

        private bool TrySelectContactBehind(HasContactIcon selected, PointerEventData eventData)
        {
            if (EventSystem.current == null)
                return false;

            using (ListPool<RaycastResult>.Get(out List<RaycastResult> hits))
            {
                EventSystem.current.RaycastAll(eventData, hits);
                bool behindSelected = false;
                foreach (HasContactIcon icon in hits.Select(hit => hit.gameObject.GetComponentInParent<HasContactIcon>()))
                {
                    if (icon == selected)
                    {
                        behindSelected = true;
                        continue;
                    }

                    if (!behindSelected ||
                        icon == null ||
                        !_icons.TryGetValue(icon.Contact, out HasContactIcon current) ||
                        current != icon ||
                        !_seeker.TrySelectContact(icon.Contact))
                        continue;

                    return true;
                }
            }

            return false;
        }

        private bool TryGetPosition(Agm88Contact contact,
                                    Vector2 halfSize,
                                    out Vector2 position)
        {
            position = Vector2.zero;
            
            if (contact.WorldDirection.sqrMagnitude == 0f)
                return false;

            Vector2 angles = RadarMath.GetGimbalAngles(_seeker.transform.InverseTransformDirection(contact.WorldDirection)), fov = _seeker.Fov;
            if (Mathf.Abs(angles.x) > fov.x * 0.5f || Mathf.Abs(angles.y) > fov.y * 0.5f)
                return false;

            Rect area = plot.rect;
            position = new Vector2(Mathf.Lerp(area.xMin + halfSize.x,
                                              area.xMax - halfSize.x,
                                              angles.x / fov.x + 0.5f),
                                   Mathf.Lerp(area.yMin + halfSize.y,
                                              area.yMax - halfSize.y,
                                              angles.y / fov.y + 0.5f));
            return true;
        }

        private void UpdateSelection()
        {
            foreach (KeyValuePair<Agm88Contact, HasContactIcon> entry in _icons)
            {
                bool selected = entry.Key == _seeker.SelectedContact;
                entry.Value.SetSelected(selected);
                if (selected)
                    entry.Value.transform.SetAsLastSibling();
            }
        }

        private void ClearIcons()
        {
            foreach (HasContactIcon icon in _icons.Values)
                RemoveIcon(icon);

            _icons.Clear();
        }
    }
}