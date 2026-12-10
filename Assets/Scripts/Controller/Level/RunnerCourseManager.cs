using UnityEngine;

namespace SixSquare
{
    public sealed class RunnerCourseManager : MonoBehaviour
    {
        [SerializeField] GameObject levelOne;
        [SerializeField] GameObject levelTwo;
        [SerializeField] EndlessCourseGenerator endlessCourse;
        int currentLevel;
        bool endlessMode;

        public bool EndlessMode => endlessMode;
        public int CurrentLevel => currentLevel;
        public string CurrentLevelName => EndlessMode ? "无尽模式" : (currentLevel == 0 ? "关卡 1" : "关卡 2");

        void Awake()
        {
            if (!levelOne)
            {
                var existing = GameObject.Find("Level_1");
                if (existing && !existing.GetComponent<RunnerCourseManager>()) levelOne = existing;
            }
            if (!levelTwo)
            {
                var prefab = Resources.Load<GameObject>("Levels/Level_2");
                if (prefab)
                {
                    var anchor = levelOne ? levelOne.transform : transform;
                    levelTwo = Instantiate(prefab, anchor.position, anchor.rotation);
                    levelTwo.name = "Level_2";
                    levelTwo.transform.localScale = anchor.lossyScale;
                }
            }
            if (!endlessCourse) endlessCourse = GetComponent<EndlessCourseGenerator>();
            if (!endlessCourse) endlessCourse = gameObject.AddComponent<EndlessCourseGenerator>();
            endlessCourse.enabled = false;
            ShowMenuBackdrop();
        }

        public void ShowMenuBackdrop()
        {
            if (endlessCourse)
            {
                endlessCourse.ClearCourse();
                endlessCourse.enabled = false;
            }
            if (levelTwo) levelTwo.SetActive(false);
            if (levelOne)
            {
                RestoreBlocks(levelOne);
                levelOne.SetActive(true);
            }
        }

        public void Configure(bool endless, int startingLevel)
        {
            endlessMode = endless;
            currentLevel = Mathf.Clamp(startingLevel, 0, 1);

            if (endlessCourse)
            {
                if (!endless) endlessCourse.ClearCourse();
                endlessCourse.enabled = endless;
            }
            if (levelOne)
            {
                bool active = !endless && currentLevel == 0;
                if (active) RestoreBlocks(levelOne);
                levelOne.SetActive(active);
            }
            if (levelTwo)
            {
                bool active = !endless && currentLevel == 1;
                if (active) RestoreBlocks(levelTwo);
                levelTwo.SetActive(active);
            }
        }

        public int AdvanceLevel()
        {
            currentLevel = (currentLevel + 1) % 2;
            if (levelOne)
            {
                bool active = currentLevel == 0;
                if (active) RestoreBlocks(levelOne);
                levelOne.SetActive(active);
            }
            if (levelTwo)
            {
                bool active = currentLevel == 1;
                if (active) RestoreBlocks(levelTwo);
                levelTwo.SetActive(active);
            }
            return currentLevel;
        }

        public void ResetForRun(Transform runner, float spawnZ)
        {
            if (endlessCourse && EndlessMode)
                endlessCourse.SetPlayer(runner, spawnZ);
        }

        static void RestoreBlocks(GameObject levelRoot)
        {
            if (!levelRoot) return;
            foreach (var block in levelRoot.GetComponentsInChildren<LevelBlock>(true))
            {
                if (!block.gameObject.activeSelf) block.gameObject.SetActive(true);
                var col = block.GetComponent<Collider>();
                if (col) col.enabled = true;
            }
        }
    }
}
