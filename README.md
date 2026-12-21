![Fusion Quiz Network](https://doc.photonengine.com/docs/img/fusion/v2/game-samples/quiz-network/quiz-network-banner.jpg)

# Fusion Quiz Network for Unity

*An official Photon Fusion sample from the [Photon](https://www.photonengine.com) team.*

A quiz game for up to 8 players with voice chat and shared drawing, built with Fusion 2 in Shared Mode and Photon Voice. It shows how to run a turn-based game without a host: the master client drives the rounds on a Master Client Object, players send their answers with an RPC, and when the master client leaves, another player takes over and the game goes on.

Players talk through Photon Voice while they play and draw over the screen to point at answers. Every player synchronizes their own drawing in real time, and everyone sees the lines in the color of their avatar.

![Question with drawings and answer reveal](https://doc.photonengine.com/docs/img/fusion/v2/game-samples/quiz-network/question.gif)
![Final results](https://doc.photonengine.com/docs/img/fusion/v2/game-samples/quiz-network/results.gif)

## Documentation

Everything else lives in the [Quiz Network documentation](https://doc.photonengine.com/fusion/v2/game-samples/quiz-network/overview):

- [Download](https://doc.photonengine.com/fusion/v2/game-samples/quiz-network/download): the project package
- [Getting Started](https://doc.photonengine.com/fusion/v2/game-samples/quiz-network/getting-started): setup, App IDs, testing with more players and how to play
- [Architecture](https://doc.photonengine.com/fusion/v2/game-samples/quiz-network/architecture): game state on the Master Client Object, answers, drawing, voice and UI

Looking for something bigger? Browse the other [Photon samples](https://www.photonengine.com/samples).
