import { SignalStoreClient } from '@signalstore/client';

const paths = [
  'kitchen.temperature', 'kitchen.target', 'kitchen.difference', 'kitchen.display', 'kitchen.updateTheDisplay', 'kitchen.lastCleaned', 'kitchen.shoppingList',
  'livingRoom.guests', 'livingRoom.isLightOn', 'livingRoom.lightColor', 'livingRoom.blindsOpening', 'livingRoom.mood',
  'laundry.timeLeft', 'garden.forecast', 'garden.everyMinute',
  'robot.position', 'robot.orientation', 'robot.turn', 'robot.placement',
];

const address = process.env['SignalStore__Address'] ?? 'http://localhost:8080';
const home = new SignalStoreClient({ address }).space('home');

for (const path of paths) {
  home.subscribe(
    path,
    value => console.log(`${path} = ${JSON.stringify(value)}`),
    state => console.log(`${path} is ${state.kind}`),
  );
}

for (const signal of ['SIGINT', 'SIGTERM'] as const) {
  process.once(signal, () => home.closeEverySubscription());
}
