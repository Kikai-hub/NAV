using System;
using System.Collections.Generic;
using UnityEngine;

namespace NAV.Story
{
    /// <summary>Every quest of the game, looked up by id (saves and dialogues name quests by id).</summary>
    [CreateAssetMenu(fileName = "QuestDatabase", menuName = "NAV/Story/Quest Database")]
    public class QuestDatabase : ScriptableObject
    {
        [SerializeField] private List<QuestDefinition> _quests = new();

        private Dictionary<string, QuestDefinition> _byId;

        public IReadOnlyList<QuestDefinition> Quests => _quests;

        public void Set(IEnumerable<QuestDefinition> quests)
        {
            _quests = new List<QuestDefinition>(quests);
            _byId = null;
        }

        public QuestDefinition Get(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return null;
            }

            if (_byId == null)
            {
                _byId = new Dictionary<string, QuestDefinition>(StringComparer.Ordinal);
                foreach (QuestDefinition quest in _quests)
                {
                    if (quest != null && !string.IsNullOrEmpty(quest.Id))
                    {
                        _byId[quest.Id] = quest;
                    }
                }
            }

            return _byId.TryGetValue(id, out QuestDefinition found) ? found : null;
        }

        private void OnValidate()
        {
            _byId = null;
        }
    }
}
