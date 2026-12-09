"use client";

import { Canvas, useThree } from "@react-three/fiber";
import { ContactShadows, OrbitControls } from "@react-three/drei";
import { useEffect } from "react";
import { WARDROBE_SPEC, type WardrobeInput } from "@/lib/wardrobe";
import { WardrobeModel } from "@/components/WardrobeModel";

function CameraPreset({ frontView, resetKey }: { frontView: boolean; resetKey: number }) {
  const camera = useThree((state) => state.camera);

  useEffect(() => {
    if (frontView) {
      camera.position.set(0, 1.1, 5.5);
    } else {
      camera.position.set(3.7, 2.45, 5.2);
    }
  }, [camera, frontView, resetKey]);

  return null;
}

export function WardrobeScene({
  config,
  doorsOpen,
  frontView,
  resetKey,
}: {
  config: WardrobeInput;
  doorsOpen: boolean;
  frontView: boolean;
  resetKey: number;
}) {
  return (
    <Canvas
      shadows
      dpr={[1, 1.6]}
      camera={{ position: [3.7, 2.45, 5.2], fov: 34 }}
      gl={{ antialias: true, alpha: false }}
      onCreated={({ gl }) => {
        gl.setClearColor("#e9e5dd");
      }}
    >
      <color attach="background" args={["#e9e5dd"]} />
      <ambientLight intensity={0.7} />
      <directionalLight
        position={[-3, 6, 5]}
        intensity={1.7}
        castShadow
        shadow-mapSize-width={1024}
        shadow-mapSize-height={1024}
      />
      <directionalLight position={[4, 3, -4]} intensity={0.55} />
      <group position={[0, 0, 0]}>
        <WardrobeModel config={config} doorsOpen={doorsOpen} />
      </group>
      <mesh rotation={[-Math.PI / 2, 0, 0]} position={[0, 0, 0]} receiveShadow>
        <planeGeometry args={[18, 18]} />
        <meshStandardMaterial {...WARDROBE_SPEC.materials.floor} />
      </mesh>
      <ContactShadows
        position={[0, 0.002, 0]}
        opacity={0.22}
        scale={7}
        blur={2.2}
        far={2.5}
        resolution={512}
      />
      <OrbitControls
        makeDefault
        target={[0, config.height / 200, 0]}
        minDistance={2.2}
        maxDistance={8}
        minPolarAngle={0.22}
        maxPolarAngle={Math.PI / 2 - 0.04}
        enablePan={false}
      />
      <CameraPreset frontView={frontView} resetKey={resetKey} />
    </Canvas>
  );
}
