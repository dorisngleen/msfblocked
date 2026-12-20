using System;
using System.Collections.Generic;
using UnityEngine;

namespace ChildPOV.EditorTools
{
    /// <summary>
    /// Which real furniture prefab goes where. Edit this asset (Assets/ChildPOV/FurnitureLayout.asset) to swap a
    /// sofa for another one, move it or resize it, then run Child POV > Build Greybox Scene again.
    /// </summary>
    [CreateAssetMenu(menuName = "Child POV/Furniture Layout", fileName = "FurnitureLayout")]
    public class FurnitureLayout : ScriptableObject
    {
        [Serializable]
        public class Slot
        {
            public string label;
            [Tooltip("Furniture prefab to place. Leave empty to keep the greybox block.")]
            public GameObject prefab;
            [Tooltip("Floor position (centre of the piece) in the apartment, metres.")]
            public Vector3 position;
            [Tooltip("Which way the FRONT of the piece faces (0 = north/+Z, 90 = east, 180 = south, -90 = west).")]
            public float facing;
            [Tooltip("Space the piece must fit in: width (side to side), height, depth (front to back), metres.")]
            public Vector3 size = new Vector3(1, 1, 1);
            [Tooltip("Off = keep the model's proportions and fit inside Size. On = stretch to fill Size exactly (good for cabinets).")]
            public bool stretch;
            [Tooltip("Extra turn if a model ends up backwards or sideways (usually 0, 90 or 180).")]
            public float extraTurn;
            [Tooltip("Greybox objects (by name) this piece replaces. They get switched off.")]
            public string[] replaces = new string[0];
        }

        [Tooltip("Furniture Mega Pack models face -Z (their back is +Z), so they are turned 180 to face 'Facing'.")]
        public float packFrontTurn = 180f;
        public List<Slot> slots = new List<Slot>();
    }
}
