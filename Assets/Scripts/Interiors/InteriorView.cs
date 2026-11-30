using StillCursed.Cameras;
using UnityEngine;

namespace StillCursed.Interiors
{
    /// <summary>
    /// The tactical indoor view. While the player is in a Building its roof comes off and the camera
    /// goes top-down. The current room is shown normally, rooms already visited are dim and grey,
    /// the rest are dark, and occupants of other rooms are hidden.
    /// </summary>
    public sealed class InteriorView : MonoBehaviour
    {
        // Must match MAX_ROOMS in RoomVisibility.hlsl.
        private const int MaxRooms = 32;

        private static readonly int RoomMinId = Shader.PropertyToID("_RoomMin");
        private static readonly int RoomMaxId = Shader.PropertyToID("_RoomMax");
        private static readonly int RoomCountId = Shader.PropertyToID("_RoomCount");

        [Header("References")]
        [SerializeField] private Transform player;
        [SerializeField] private CameraRigController cameraRig;
        [Tooltip("Height above the player's feet used to decide which room they're in.")]
        [SerializeField, Min(0f)] private float playerSampleHeight = 1f;

        [Header("Look of rooms you're not in")]
        [SerializeField, Range(0f, 1f)] private float undiscoveredBrightness = 0.03f;
        [SerializeField, Range(0f, 1f)] private float discoveredBrightness = 0.4f;
        [SerializeField, Range(0f, 1f)] private float discoveredSaturation = 0f;
        [Tooltip("Seconds for a room to fade between looks.")]
        [SerializeField, Min(0.01f)] private float fadeTime = 0.25f;

        private readonly Vector4[] roomMins = new Vector4[MaxRooms];
        private readonly Vector4[] roomMaxes = new Vector4[MaxRooms];

        private Building[] buildings;
        private Room[] rooms;
        private float[] brightness;
        private float[] saturation;
        private RoomOccupant[] occupants;
        private Building currentBuilding;
        private Room currentRoom;

        /// <summary>True while the player is in a building, with the top-down indoor view.</summary>
        public bool IsIndoors => currentBuilding != null;

        private void Start()
        {
            // Gathered once at scene start; buildings or guards spawned later would need to register.
            buildings = FindObjectsByType<Building>(FindObjectsSortMode.None);
            occupants = FindObjectsByType<RoomOccupant>(FindObjectsSortMode.None);
            rooms = FindObjectsByType<Room>(FindObjectsSortMode.None);

            if (rooms.Length > MaxRooms)
            {
                Debug.LogWarning($"[{nameof(InteriorView)}] More than {MaxRooms} rooms; the extra ones stay fully visible.", this);
                System.Array.Resize(ref rooms, MaxRooms);
            }

            brightness = new float[rooms.Length];
            saturation = new float[rooms.Length];
            for (int i = 0; i < rooms.Length; i++)
            {
                brightness[i] = undiscoveredBrightness;
            }
        }

        private void OnDisable()
        {
            // Shader globals outlive Play mode, so clear them or the editor keeps dark rooms.
            Shader.SetGlobalFloat(RoomCountId, 0f);
        }

        private void LateUpdate()
        {
            Vector3 point = player.position + Vector3.up * playerSampleHeight;

            UpdateBuilding(point);
            UpdateRoom(point);
            UpdateRoomLooks();
            UpdateOccupants();
        }

        private void UpdateBuilding(Vector3 point)
        {
            Building building = null;
            for (int i = 0; i < buildings.Length; i++)
            {
                if (buildings[i].Contains(point))
                {
                    building = buildings[i];
                    break;
                }
            }

            if (building == currentBuilding)
            {
                return;
            }

            if (currentBuilding != null)
            {
                currentBuilding.SetOpenedUp(false);
            }

            currentBuilding = building;
            currentRoom = null;

            if (currentBuilding != null)
            {
                currentBuilding.SetOpenedUp(true);
            }

            cameraRig.SetInteriorView(currentBuilding != null);
        }

        private void UpdateRoom(Vector3 point)
        {
            if (currentBuilding == null)
            {
                return;
            }

            // In a doorway no room matches; keep the last one so the view doesn't flicker.
            Room room = currentBuilding.FindRoom(point);
            if (room != null)
            {
                currentRoom = room;
                currentRoom.MarkDiscovered();
            }
        }

        private void UpdateRoomLooks()
        {
            // Unscaled: fades keep working if time is slowed.
            float step = Time.unscaledDeltaTime / fadeTime;

            for (int i = 0; i < rooms.Length; i++)
            {
                bool isCurrent = rooms[i] == currentRoom;
                float targetBrightness = isCurrent ? 1f : rooms[i].IsDiscovered ? discoveredBrightness : undiscoveredBrightness;
                float targetSaturation = isCurrent ? 1f : discoveredSaturation;

                brightness[i] = Mathf.MoveTowards(brightness[i], targetBrightness, step);
                saturation[i] = Mathf.MoveTowards(saturation[i], targetSaturation, step);

                Vector3 min = rooms[i].Bounds.min;
                Vector3 max = rooms[i].Bounds.max;
                roomMins[i] = new Vector4(min.x, min.y, min.z, brightness[i]);
                roomMaxes[i] = new Vector4(max.x, max.y, max.z, saturation[i]);
            }

            Shader.SetGlobalVectorArray(RoomMinId, roomMins);
            Shader.SetGlobalVectorArray(RoomMaxId, roomMaxes);
            Shader.SetGlobalFloat(RoomCountId, rooms.Length);
        }

        private void UpdateOccupants()
        {
            for (int i = 0; i < occupants.Length; i++)
            {
                occupants[i].SetHidden(IsInUnseenRoom(occupants[i].SamplePoint));
            }
        }

        private bool IsInUnseenRoom(Vector3 point)
        {
            for (int i = 0; i < rooms.Length; i++)
            {
                if (rooms[i] != currentRoom && rooms[i].Contains(point))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
