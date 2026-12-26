# Roadmap

This is the plan for building the game. I'm making this game on my own, so I want to keep things manageable and build it one piece at a time.

The main idea is a cozy 2D farming game where you grow crops, discover new plants, and experiment with different combinations. I want the farming to feel satisfying, but I also want discovering and collecting plants to be a big part of the game. Kinda like that Dragon island or smt

# 1. Get the basics working DONE

Before adding any actual farming, I need to get the world and grid working properly.

- Set up the Unity project and main scene. DONE
- Set up the camera. DONE
- Create the Grid and Tilemaps. DONE
- Set up the ground Tilemap. DONE
- Set up the Tilemap used for displaying the mouse highlight. DONE
- Get the mouse position in the world. DONE
- Convert the mouse position into a grid cell. DONE
- Make the correct tile highlight when I move the mouse. DONE
- Make sure the highlight disappears when the mouse leaves the playable area. DONE
- Set up the farm boundaries. DONE
- Make sure the grid still works when the camera moves or zooms. DONE

# 2. Build the farming area DONE

Now that the grid works, I can start making the actual farm.

- Make a clear distinction between normal ground and farmland. DONE
- Add the ability to till soil. DONE
- Add the ability to water soil. DONE
- Make sure each tile remembers its own state. DONE
- Display the correct appearance for each soil state. DONE
- Prevent interactions with tiles that shouldn't be usable. DONE

# 3. Get crops working DONE

- Add a way to plant seeds. DONE
- Make sure seeds can only be planted in suitable soil. DONE
- Make crops grow over real time. DONE
- Add different growth stages. DONE
- Display the correct sprite for each growth stage. DONE
- Make watering speed up growth. DONE- Only grow with water
- Make crops grow even when I'm not actively interacting with them. DONE
- Add harvesting. DONE
- Give the player the correct amount of produce after harvesting. DONE 
- Make sure harvested crops leave the soil in the correct state. DONE

The first crop will be the turnip: DONE

- Growth time: 24 seconds.
- Growth stages: 6.
- Seed cost: 1.
- Harvest yield: 2 turnips.

# 4. Add an inventory DONE

- Create an inventory system. DONE
- Add and remove items. DONE
- Keep track of item quantities. DONE
- Display the inventory on screen. DONE
- Add seeds to the inventory. DONE
- Ability to sell Seeds DONE
- Make planting consume Money. DONE
- Make harvesting add crops. DONE
- Handle items that the player doesn't have enough of. DONE

# 5. Make adding new crops easier DONE

- Create a CropDefinition. DONE
- Create a way to keep track of all available crops. DONE
- Move the turnip's information into a CropDefinition. DONE
- Make sure the farming system works with different crop definitions. DONE
- Add a few more crops to test it. DONE
- Make sure adding a crop doesn't require changing the farming system itself. DONE

# 6. Add the botanical journal DONE

- Create the journal interface. DONE
- Display discovered crops. DONE
- Show information about each crop. DONE
- Keep track of which crops the player has discovered. DONE
- Show undiscovered entries without revealing everything. DONE
- Add descriptions and other information to crop entries. DONE
- Make discovering a new crop feel rewarding. DONE

# Playtester feedback DONE

- Sell/Buy difference is unclear, DONE
- Grow finished unclear at first, DONE
- Escape to close DONE!
- Max button in shop to sell/buy, DONE
- Cant select empty slots, DONE
- Incorrect slot selected in Inventory sometimes, DONE FUCK YEAH
- Untill when watered DONE
- Inventory hotbar changes unclear, clicking insteasd of hotkeys would be best. DONE
- Hotkey menu, DONE
- Layering FUCKED (easy fix) DONE
- Money clears and money gets spend on seeds, DONE
- Got free seeds ?!?, AND SEEDS DISSAPEAR WTF I GOT 1000 SEEDS HUH Was a duplicate
- Hotbar slots cannot be selected DONE
- You can delete tools DONE
- UI overlay (?) I forgot, so done!

# 7. Add crop experimentation and alchemy DONE
- Decide how crop combinations should work. DONE
- Create a system for defining combinations. DONE
- Add a way to combine or experiment with crops. DONE
- Make successful experiments unlock new plants. DONE
- Make unsuccessful experiments give useful feedback. DONE
- Add discovered results to the botanical journal. DONE
- 2 Types of experiment results: New species, and New types. DONE
- Recipe book DONE
- To get more of the new crop, use the recipe book/ crafting menu seperate from experimenting DONE
- Make sure combinations aren't completely random or impossible to figure out. I think DONE
- New species are like pumpkins, turnips DONE
- New types are like orange turnips or modified turnips with quicker grow time SCRAPPED
- A lot should be procedural DONE

# Playtester feedback P2

- Scroll wheel for inventory  DONE
- Gold doesnt match between Overlay and shop DONE
- Duplicate shop items DONE
- Inventory count wraps DONE
- Inventory shift click DONE
- Display always swift DONE
- Input number at shop  DONE
- Shop should not shop selling items before unlocked DONE
- You cannot sell modified crops.. DONE
- You cannot experiment to types with modified crops DONE
- Journal reports incorrect discovered amounts DONE
- UI overlaps in recipe book. DONE
- Experiment tab gets cluttered aswell DONE(For now)
- Sort Modes, value, quantity, type, date etc. (Not a big deal, and complicated) DONE
- Tutorial needed Moved to main roadmap NEXT
- ADD LEEK (Will do when I have art motivation)

# Playtester feedback Batch3

- Main menu overlays settings DONE
- Shop sell all button DONE
- crafting sometimes gives plants not seeds DONE
- Pause game on menu is annoying DONE
- recipe menu shows the same recipe multiple times DONE
- Recipe craft isnt grayed out DONE
- Inventory sort mdoe should change sprites DONE
- Recipe tab doesnt align DONE
- Icons should be in experiment tab aswell DONE
- Icons should be in dragging DONE
- Goal popup is way too big DONE
- crop name in inventory DONE
- More crafting feedback DONE
- Crafting doesnt work with modified crops? DONE
- Modified crops from modiferes are not saved DONE
- 2 of the same plant should give seeds of that plant DONE
- Experiments can sometimes not give any boosts DONE
- Click drag watering is a bit weird

# 8. Expand the world

- Combined crops should go to output, not inv first DONE
- Make hack club Readme (DONE, for a bit)
- Hint for Journal items, like BuyInShop or a sweet veggetable DONE
- Make tile store water amount, not just binary (could be another mutation) DONE 
- Pause menu, DONE
- Goals are needed. DONE
- Create GridLock system DONE
- Icon for crop modifier DONE needs polishing
- Tutorial
- Story
- I want to make a massive tree graph of all plants, multiple combinations can give same result, (Not important at all for if Im geeked)
- Create the world layout.

# 9. Improve the visuals and sound
 
- Add sprites for the crops and their growth stages. DONE
- Improve the inventory and journal interfaces. DONE
- Make the ground and soil tiles look good. DONE
- Varient names should have a space DONE
- Add P for pause hotkey DONE
- Every save load rewards goals DONE
- Add secret achievemnts DONE
- Make goal icons
- Make leek cooler
- Make SFX
- UI Updating, align everything and new assets ONGOING
- Add sound effects for planting, watering, and harvesting. NEXT
- Add background music. NEXT
- Add small visual details that make the world feel alive.

# 10. Saving and finishing the game

- Save the inventory. DONE
- Save the state of every farm tile. DONE
- Save crop growth progress. DONE
- Save discovered plants. DONE
- Save journal progress. DONE
- Save recipes DONE
- Load everything correctly when starting the game. DONE
- Test saving and loading in different situations. DONE
- Fix bugs and awkward interactions. NEEDS MORE TESTING
- Balance crop growth times and harvest amounts. DONE, BUT NEEDS TESTING
- Make sure the game doesn't lose progress unexpectedly. SHOULD BE DONE

# Actually Finishing

- Main Menu Need better design
- Itch.io Page DONE
- Finalize README

# What I want the first playable version to include

- A working grid and farm. DONE
- Mouse-based tile selection. DONE
- Tilling and watering. DONE
- Planting and harvesting. DONE
- A few different crops. DONE
- Crops that grow over real time. DONE
- A working inventory. DONE
- Basic crop definitions. DONE
- A simple botanical journal. DONE
- Saving and loading. DONE

# A few things to keep in mind

- I'm building this myself, so I should avoid making things unnecessarily complicated.
- I should get individual features working before combining them.
- I shouldn't add systems just because they might be useful someday.
- I should test things as I go instead of leaving all testing until the end.
- I should commit working changes to Git regularly.
- If something becomes too complicated, I should stop and figure out whether there's a simpler way to do it.
- I should focus on making the game enjoyable, not just getting tasks checked off.

**Most importantly: I want to finish a small, playable game before I start trying to make the huge version in my head.**

# Adition brainstorm
- Goal system,
    - Pop up animtion,
    - Animation for the progress,
    - Basically pop up with progress bar,
    - Different tiers of achievements for money, plant amount
    - Also hidden achievements,
    - Should also be in a seperate UI panel aswell as the popup,
    - Gold rewards gold and recipe hints or smt,
    -

