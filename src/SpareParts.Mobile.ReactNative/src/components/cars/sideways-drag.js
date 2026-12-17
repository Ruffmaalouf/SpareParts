// Up and down must keep scrolling the screen, so only a clear sideways move turns the car.
function isSidewaysDrag(_event, gesture) {
  return Math.abs(gesture.dx) > 6 && Math.abs(gesture.dx) > Math.abs(gesture.dy);
}

module.exports = { isSidewaysDrag };
