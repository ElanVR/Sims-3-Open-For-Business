# Open For Business for The Sims 3 0.40.19

This release covers everything since 0.40.10, including versions 0.40.11 to 0.40.18, which were never published here. The main changes are an inventory for food displays, restocking with your own harvest, the original shopping basket and The Sims 2 particle effects.

## Installation
1. Close the game.
2. Put `Elanvr_OpenForBusiness_TS3.package` in your `Mods/Packages` folder, replacing the previous version. It is a single, complete package.

The mod is still in beta. A new save is recommended. If you use an existing one, make a copy first.

## Produce stands, freezers and refrigerators
This applies to the GazeEase and VeggiStuf produce stands, the PoleAir freezer, and the FoodShrine and FoodTemple refrigerators.

### In your business
- **View Contents** opens an inventory window like the one of a home fridge. Products go in and out there, and are no longer placed on the furniture one by one.
- Each one holds up to 50 items: ingredients and prepared food only.
- **Stock Ingredients...** shows a picture and the price of each product, and lets you choose the quantity. What you buy goes into the inventory, but is not on sale yet. On other shelves you can now choose the quantity too.
- **Put Contents Up for Sale** puts everything inside on sale. Use it again after adding more.
- You can also remove the contents from sale or change their price.
- The furniture looks full while there is something inside, and empty when there is not. The freezer and both refrigerators now have their original full models from The Sims 2. What you see inside is decoration: Sims receive Sims 3 ingredients.

### Buying
- **Buy** shows what is inside, with pictures, prices and units. Your Sim can take several products and several units at once, and pays at the register as usual.

### On community lots without an owner
- Produce stands, freezers, refrigerators and the Decra-Chill display fill themselves, **only if they are empty**. Anything placed by hand is respected.
- What is sold comes back after the customer pays.
- When you open Buy or Build Mode there, the town's food is removed so you can place your own. Whatever is still empty fills up again when you return to the game.
- If a household buys the lot, the town's food is removed. Items placed by hand stay.

### Existing saves
- Ingredients and food already in this furniture move into the new inventory by themselves, and keep their price and sale status.
- If you sell the furniture, its contents go to the family inventory.
- The Decra-Chill display and the other shelves still show each item in its place.

## Restocking harvested products
- Restocking an ingredient now uses an identical one you already have first, at no cost: from the worker's inventory, the family inventory or loose on the lot. It is never picked from a plant. If there is none, it is bought as before.
- Seeds and harvestables that are not ingredients could not be restocked. Now they can, in the same way, but they are never bought: if you have none left, the space waits.
- The sale price follows the quality of the new unit, unless you set your own price.
- It works for the owner and for employees.

## The shopping basket
- As in The Sims 2, a Sim who takes food from a shop refrigerator, freezer or produce stand carries it in a basket until they pay. Adults and children use it.
- Anything else they buy on the same trip goes in the same basket. If they give up, the basket is left on the floor instead of a bag.
- Purchases without food still use the shopping bag.

## Choosing a register
- Staffed registers come first. Among them, each customer weighs the distance and the line: every person ahead counts as 8 tiles. Before, a tie could send someone across the whole lot. A register on another floor counts as farther away.
- When you choose **Pay for Items** on a register, your Sim pays at that one. They only go to another if they cannot reach it.
- A customer waiting at a register without a cashier moves to the end of the line of a staffed one as soon as there is one.

## Salon chair
- The stylist now steps on the pedal when raising and lowering the chair, instead of pumping in the air. The pedal is now on the left side. This differs from The Sims 2 on purpose: in the original files the foot and the pedal do not match either.
- The stylist rests the left hand on the backrest while pumping, and a sudden jerk of the arm in the bad result is gone.
- Chairs already placed in your saves update by themselves.

## Particle effects
The mod's animations now show the original visual effects from The Sims 2, which were missing:
- **Salon:** the cloud around the customer's head, falling hair, and hair brushed off the chair.
- **Sales:** the sparkles of Manipulate.
- **Lemonade stand:** juice, sugar, pouring lemonade and the slices in the pitcher.
- **Workstations:** the cloud of shavings, petals or sparks when a piece is finished, and the red light of the toy bench.
- **Toys:** water from the water wiggler, the fire truck siren, the toy robot's lights, the evil kite's lightning and ashes, and the stars and dizziness of the Twirl.
- **Robots:** the watering robot's water, the cleaning robot's dust, the sentry's siren, and smoke and sparks from robots working while broken.
- **Servo:** the rings of light when it is activated.
- **Snapdragons:** the pollen cloud around the plant.

## Known limitations
- The original sound of taking the basket is not included.
- Putting groceries away at home with the basket, as in The Sims 2, is not included.
- The blur of the spinning Twirl and one loose piece of the evil kite are not included. They are 3D models in The Sims 2, not particles.
- Business wishes (#14), the missing shop objects (#21) and further animation fixes are still pending.

## Testing
- All 61 automated test suites pass.
- The new inventory, buying, restocking and register choice were also played in the game, on a test save, with test builds of the same code. The final package itself has not been opened in the game yet.
- An employee restocked harvested tomatoes, lettuce and seeds in the game. The owner uses the same rule, but was not tested with harvested products.
- Saving and loading the new inventory was tested before the harvest change was added, and not repeated afterwards.
- Not checked: long-running existing saves.
