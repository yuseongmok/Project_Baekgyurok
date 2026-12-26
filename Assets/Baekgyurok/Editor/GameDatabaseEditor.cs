using System;
using System.Collections.Generic;
using Baekgyurok.Data;
using UnityEditor;
using UnityEngine;

namespace Baekgyurok.Editor
{
    /// <summary>
    /// GameDatabase.cs의 직렬화된 표를 선택한 에셋에서 직접 읽어 표시
    /// CombatRows.cs의 미지정 수치와 연속 타격 계수를 구분
    /// </summary>
    [CustomEditor(typeof(GameDatabase))]
    public sealed class GameDatabaseEditor : UnityEditor.Editor
    {
        // Inspector별 탐색 상태

        // 표 이름과 행의 모든 값에 적용할 검색어
        private string query = "";

        // 현재 펼친 표와 행의 경로
        private readonly HashSet<string> expanded = new();


        // 비공개 직렬화 필드를 포함해 표 단위로 표시
        public override void OnInspectorGUI()
        {
            serializedObject.UpdateIfRequiredOrScript();
            EditorGUILayout.HelpBox("읽기 전용입니다. 수치는 원본 CSV에서 수정하세요.", MessageType.Info);
            query = EditorGUILayout.TextField("검색", query);

            // 숨김 특성이 있는 표도 포함하고 Unity 내부 필드는 제외
            var table = serializedObject.GetIterator();
            if (!table.Next(true)) return;

            do
            {
                if (table.propertyType != SerializedPropertyType.Generic) continue;

                // CombatTable의 원본 행 배열
                var rows = table.FindPropertyRelative("rows");
                if (rows != null && rows.isArray)
                    DrawTable(rows, Column(table));
            }
            while (table.Next(false));
        }


        // 검색 중에는 일치하는 행이 있는 표만 자동으로 펼침
        private void DrawTable(SerializedProperty rows, string name)
        {
            // 표 이름 검색은 해당 표의 전체 행을 반환
            bool searching = !string.IsNullOrWhiteSpace(query);

            // 검색하지 않을 때는 접힌 표의 행을 순회하지 않음
            string title = $"{name}  ({rows.arraySize})";
            if (!searching && !Fold(rows.propertyPath, title)) return;

            // 검색 결과의 첫 행 위에만 표 제목 표시
            bool header = false;
            for (int i = 0; i < rows.arraySize; i++)
            {
                // 한 행의 이름과 키를 CSV 순서로 조합
                var row = rows.GetArrayElementAtIndex(i);

                // 값 검색 시에도 행 제목은 식별 정보로 제한
                string label = Describe(row, name, out bool match);
                if (searching && !match) continue;

                if (searching && !header)
                {
                    EditorGUILayout.LabelField(title, EditorStyles.boldLabel);
                    header = true;
                }

                using (new EditorGUI.IndentLevelScope())
                {
                    if (Fold(row.propertyPath, label))
                        DrawFields(row);
                }
            }
        }


        // 에셋의 직렬화 상태를 바꾸지 않고 접기 상태만 갱신
        private bool Fold(string path, string label)
        {
            if (EditorGUILayout.Foldout(expanded.Contains(path), label, true))
            {
                expanded.Add(path);
                return true;
            }

            expanded.Remove(path);
            return false;
        }


        // 행 식별자와 이름, 계열, 등급, 효과 종류 표시
        private string Describe(SerializedProperty row, string name, out bool match)
        {
            // 표 이름 또는 개별 셀에서 부분 일치 검사
            match = name.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;

            // 행의 직접 자식만 방문
            var field = row.Copy();

            // 복합 키의 구분자
            string label = "";
            if (!field.Next(true)) return name;

            do
            {
                // 검색 및 제목 구성에 쓸 원본 열 이름
                string column = Column(field);
                if (column is "Id" or "Level" or "Name" or "SkillId" or "MonsterId" or "WeaponId" or
                    "Grade" or "Kind" or "Region" or "Rank" or "Family" or "Element" or "Slot")
                    label += (label.Length == 0 ? "" : " · ") + Value(field);

                if (!match)
                    match = Value(field).IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
            }
            while (field.Next(false) && field.depth > row.depth);

            return label;
        }


        // 긴 설명도 줄바꿈하여 읽을 수 있도록 표시
        private static void DrawFields(SerializedProperty row)
        {
            // 원본 열의 순서 유지
            var field = row.Copy();
            if (!field.Next(true)) return;

            using (new EditorGUI.IndentLevelScope())
            {
                do
                {
                    EditorGUILayout.LabelField($"{Column(field)}   {Value(field)}", EditorStyles.wordWrappedLabel);
                }
                while (field.Next(false) && field.depth > row.depth);
            }
        }


        // 자동 속성의 내부 필드명을 CSV 열 이름으로 변환
        private static string Column(SerializedProperty field) =>
            field.name.Replace("<", "").Replace(">k__BackingField", "") switch
            {
                "Key" => "Level",
                "coefficientsPercent" => "CoefficientsPercent",
                var name => name
            };


        // 미지정 수치와 0을 구분하고 배열은 타격 순서대로 표시
        private static string Value(SerializedProperty field)
        {
            if (field.propertyType == SerializedPropertyType.Enum)
                return field.enumValueIndex < 0 ? field.intValue.ToString() : field.enumNames[field.enumValueIndex];

            if (field.propertyType == SerializedPropertyType.String)
                return field.stringValue;

            if (field.isArray)
            {
                // 평타 콤보 계수 목록
                var hits = new string[field.arraySize];
                for (int i = 0; i < hits.Length; i++)
                    hits[i] = field.GetArrayElementAtIndex(i).floatValue.ToString();

                return string.Join(" / ", hits);
            }

            if (field.propertyType == SerializedPropertyType.Generic)
                return field.FindPropertyRelative("<HasValue>k__BackingField").boolValue
                    ? field.FindPropertyRelative("number").floatValue.ToString() : "—";

            return field.boxedValue.ToString();
        }
    }
}
