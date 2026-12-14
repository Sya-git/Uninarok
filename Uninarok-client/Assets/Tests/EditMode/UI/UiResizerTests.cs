using NUnit.Framework;
using UnityEngine;

namespace Uninarok.UI.Tests
{
    // SPEC-0026 FR-3 (PLAN-0026 4.5, D9, 6): o passo do redimensionamento. Escritos antes do código (T4.1).
    [Ignore("pending T4.2")]
    public class UiResizerTests
    {
        static readonly Vector2 Cell = new Vector2(32, 40);
        static readonly Vector2Int Start = new Vector2Int(7, 4), Min = new Vector2Int(6, 3), Max = new Vector2Int(9, 8);

        [TestCase(0f, 0f, 7, 4)]
        [TestCase(15f, 19f, 7, 4)] // menos da metade da célula
        [TestCase(17f, 21f, 8, 5)] // mais da metade
        [TestCase(-15f, -19f, 7, 4)]
        [TestCase(-17f, -21f, 6, 3)]
        [TestCase(64f, 0f, 9, 4)] // cada eixo com a sua célula
        [TestCase(0f, 120f, 7, 7)]
        public void Steps_RoundDeltaOverCell(float x, float y, int columns, int rows)
        {
            Assert.AreEqual(new Vector2Int(columns, rows), UiResizer.Steps(Start, new Vector2(x, y), Cell, Min, Max));
        }

        [TestCase(-1000f, -1000f, 6, 3)]
        [TestCase(1000f, 1000f, 9, 8)]
        [TestCase(1000f, -1000f, 9, 3)]
        public void Steps_StayWithinMinAndMax(float x, float y, int columns, int rows)
        {
            Assert.AreEqual(new Vector2Int(columns, rows), UiResizer.Steps(Start, new Vector2(x, y), Cell, Min, Max));
        }
    }
}
