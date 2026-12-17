import UnityGame from "./unity-game";

// The whole page is the game.
export default function Home() {
  return (
    <main className="fixed inset-0 bg-black">
      <UnityGame />
    </main>
  );
}
