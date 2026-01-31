using Doozy.Engine.UI;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

public static class GameUtils
{
    public static Vector3 StringToVector3(string s)
    {
        float[] newPosCoordinates = s.Substring(1, s.Length - 2).Split(new string[] { ", " }, StringSplitOptions.None).Select(x => float.Parse(x)).ToArray();
        return new Vector3(newPosCoordinates[0], newPosCoordinates[1], newPosCoordinates[2]);
    }
    public static string TeamToDisplayName(UnitTeam team)
    {
        switch (team)
        {
            case UnitTeam.RED:
                return "Republic of Redland";
            case UnitTeam.BLUE:
                return "Republic of Baurasia";
            default:
                return "Neutral";
        }
    }

    public static string TeamToShortName(UnitTeam team)
    {
        switch (team)
        {
            case UnitTeam.RED:
                return "Redland";
            case UnitTeam.BLUE:
                return "Baurasia";
            default:
                return "Neutral";
        }
    }


    /// <summary>
    /// combines url and its subpath
    /// </summary>
    /// <param name="uri1"></param>
    /// <param name="uri2"></param>
    /// <returns></returns>
    public static string CombineUrl(string uri1, string uri2)
    {
        uri1 = uri1.TrimEnd('/');
        uri2 = uri2.TrimStart('/');
        return string.Format("{0}/{1}", uri1, uri2);
    }

    /// <summary>
    /// generate a id of length
    /// </summary>
    /// <param name="charAmount"></param>
    /// <returns></returns>
    public static string GenID(int charAmount = 0, bool useUpper = true)
    {
        string glyphs = "abcdefghijklmnopqrstuvwxyz0123456789"; //add the characters you want
        if (useUpper)
        {
            glyphs = glyphs.ToUpperInvariant();
        }
        string result = "";
        for (int i = 0; i < charAmount; i++)
        {
            result += glyphs[UnityEngine.Random.Range(0, glyphs.Length)];
        }
        return result;
    }

    // turn mesh from 2d to 3d
    public static (List<Vector3>, Vector2[], int[]) SolidifyMesh(List<Vector3> vertices, float heightOffset)
    {
        int vertexCount = vertices.Count;
        List<Vector3> vertices3D = new List<Vector3>(vertices);

        // add additional vertices
        for (int i = 0; i < vertexCount; i++)
        {
            Vector3 vertex = vertices[i];
            vertices3D.Add(new Vector3(vertex.x, vertex.y + heightOffset, vertex.z));
        }

        // calculate uvs
        Vector2[] uv = new Vector2[vertices3D.Count];
        for (int x = 0; x < vertices3D.Count; x++)
        {
            if ((x % 2) == 0)
            {
                uv[x] = new Vector2(0, 0);
            }
            else
            {
                uv[x] = new Vector2(1, 1);
            }
        }

        // calculate triangles
        int[] triangles = new int[(2 * vertices3D.Count - 2) * 3];
        int triangleIdx = 0;
        // add triangles for top and bottom faces
        for (int vertexIdx = 1; vertexIdx < vertexCount - 1; vertexIdx++)
        {
            // top layer triangle
            triangles[triangleIdx] = 0;
            triangles[triangleIdx + 1] = vertexIdx;
            triangles[triangleIdx + 2] = vertexIdx + 1;

            // bottom layer triangle
            triangles[triangleIdx + 3] = vertexCount;
            triangles[triangleIdx + 4] = vertexCount + vertexIdx;
            triangles[triangleIdx + 5] = vertexCount + vertexIdx + 1;

            triangleIdx += 6;
        }

        // add triangles for side faces
        for (int vertexIdx = 0; vertexIdx < vertexCount; vertexIdx++)
        {
            if (vertexIdx == 0)
            {
                triangles[triangleIdx] = 0;
                triangles[triangleIdx + 1] = vertexCount - 1;
                triangles[triangleIdx + 2] = vertexCount - 1 + vertexCount;

                triangles[triangleIdx + 3] = 0;
                triangles[triangleIdx + 4] = vertexCount - 1 + vertexCount;
                triangles[triangleIdx + 5] = vertexCount;
            }
            else
            {
                triangles[triangleIdx] = vertexIdx - 1;
                triangles[triangleIdx + 1] = vertexIdx;
                triangles[triangleIdx + 2] = vertexIdx + vertexCount;

                triangles[triangleIdx + 3] = vertexIdx - 1;
                triangles[triangleIdx + 4] = vertexIdx + vertexCount;
                triangles[triangleIdx + 5] = vertexIdx - 1 + vertexCount;
            }

            triangleIdx += 6;
        }

        return (vertices3D, uv, triangles);
    }

    /// <summary>
    /// add to queue a dismissable popup (one button to dismiss this popup)
    /// </summary>
    /// <param name="msg"></param>
    public static void ShowSuccessPopup(string msg = null, string header = null)
    {
        UIPopup successPopup = UIPopupManager.GetPopup(Constants.SUCCESS_POPUP_NAME);
        if (msg != null)
        {
            successPopup.Data.Labels[1].GetComponent<TMP_Text>().text = msg;
        }
        if (msg != null)
        {
            successPopup.Data.Labels[0].GetComponent<TMP_Text>().text = header;
        }
        UIPopupManager.AddToQueue(successPopup);
    }

    /// <summary>
    /// convert a unix timestamp (in seconds) to readable date string
    /// </summary>
    /// <param name="unixTimeStamp"></param>
    /// <returns></returns>
    public static DateTime UnixTimeStampToDateTime(double unixTimeStamp)
    {
        // Unix timestamp is seconds past epoch
        DateTime dateTime = new DateTime(1970, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc);
        dateTime = dateTime.AddSeconds(unixTimeStamp).ToLocalTime();
        return dateTime;
    }

    public static string DtToDisplayString(DateTime dt)
    {
        return $"{dt.ToLongDateString()} {dt.ToShortTimeString()}";
    }

    public static string SecondsToTimeLeft(long numSeconds)
    {
        string result = "";

        if (numSeconds / 86400 >= 1)
        {
            result = (numSeconds / 86400).ToString() + (numSeconds / 86400 == 1 ? " day" : " days");
        }
        else if (numSeconds / 3600 >= 1)
        {
            result = (numSeconds / 3600).ToString() + (numSeconds / 3600 == 1 ? " hour" : " hours");
        }
        else if (numSeconds / 60 >= 1)
        {
            result = (numSeconds / 60).ToString() + (numSeconds / 60 == 1 ? " minute" : " minutes");
        }
        else
        {
            result = numSeconds + (numSeconds == 1 ? " second" : " seconds");
        }

        return result;
    }

    /// <summary>
    /// Get world space vector given angle on the XZ plane, taking into account elevation on Y axis.
    /// </summary>
    /// <param name="angle">Angle on XZ plane in degrees</param>
    /// <param name="elevation">Elevation angle on Y axis in degrees </param>
    /// <returns></returns>
    public static Vector3 GetVectorFromAngle(float angle, float elevation = 0f)
    {
        float angleRad = angle * (Mathf.PI / 180f);

        return new Vector3(
            Mathf.Cos(angleRad),
            Mathf.Tan(Mathf.Sin(angleRad) * elevation * Mathf.PI / 180f),
            Mathf.Sin(angleRad)
        );
    }
}
