using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Mathematics;


public struct VertexData
{
	public Vector3 position;
	public float terrainType;

}
public struct PointData
{
    public float density;
    public float terrainType;
};

public struct Deformation
{
	public Vector3 position;
	public float radius;
	public float blend;
	public float noiseFreq;
	public float noiseOct;
	public float noiseAmp;
	public float noiseLac;
	public float noisePers;


	public Deformation(Vector3 _position, float _radius, float _blend, float _noiseFreq, float _noiseAmp, float _noiseOct, float _noiseLac, float _noisePers)
	{
		position = _position;
		radius = _radius;
		blend = _blend;
		noiseFreq = _noiseFreq;
		noiseAmp = _noiseAmp;
		noiseOct = _noiseOct;
		noiseLac = _noiseLac;
		noisePers = _noisePers;
	}
}
