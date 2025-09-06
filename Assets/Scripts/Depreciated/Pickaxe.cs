using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.Threading.Tasks;

public class Pickaxe : MonoBehaviour
{
    public MarchingCubes marchingCubes;


    public void DeformTerrain(Deformation deformation)
    {

        marchingCubes.DeformChunks(deformation, 0.8f);
    }
}
